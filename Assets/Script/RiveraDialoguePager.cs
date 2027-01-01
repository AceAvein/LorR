using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Continuous Dr. Rivera Talk paging: when a line does not fit the Talk box,
/// overflow continues on the next page (word-safe). Never silently truncates a paragraph.
/// </summary>
public static class RiveraDialoguePager
{
    public static string PhaseLabel(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2: return "Phase II";
            case 3: return "Phase III";
            case 4: return "Phase IV";
            default: return "Phase I";
        }
    }

    /// <summary>Prefix dialogue with the active phase unless it already names that phase.</summary>
    public static string WithPhase(string line, int phase)
    {
        string label = PhaseLabel(phase);
        if (string.IsNullOrEmpty(line))
            return label + ".";

        if (line.IndexOf(label, StringComparison.OrdinalIgnoreCase) >= 0)
            return line;

        return label + ". " + line;
    }

    static bool skipRequested;
    static bool lastLineSkipped;

    public static bool WasSkipped => skipRequested;
    public static bool LastLineSkipped => lastLineSkipped;

    public static void RequestSkip()
    {
        skipRequested = true;
    }

    public static void BeginLine(TMP_Text talkText)
    {
        skipRequested = false;
        lastLineSkipped = false;
        RiveraDialogueSkip.EnsureForTalk(talkText);
        if (talkText == null)
            RiveraDialogueSkip.EnsureAllTalkBoxes();
    }

    public static bool ConsumeSkip()
    {
        if (!skipRequested)
            return false;
        skipRequested = false;
        return true;
    }

    public static IEnumerator WaitSkippable(float seconds)
    {
        float remaining = Mathf.Max(0f, seconds);
        while (remaining > 0f)
        {
            if (ConsumeSkip())
            {
                lastLineSkipped = true;
                StopActiveVoices();
                yield break;
            }

            remaining -= Time.deltaTime;
            yield return null;
        }
    }

    public static void StopActiveVoices()
    {
        ObjectPlacementGuidedVoices.Stop();
        PenTraceGuidedVoices.Stop();
        BallDropGuidedVoices.Stop();
        ReactionLightGuidedVoices.Stop();
    }

    public static IEnumerator TypePaged(
        TMP_Text talkText,
        string fullText,
        float fontSize,
        float charsPerSecond,
        float pageHoldSeconds = 1.35f)
    {
        RiveraDialogueSkip.EnsureForTalk(talkText);

        if (talkText == null)
        {
            yield return WaitSkippable(Mathf.Max(1.2f, (fullText != null ? fullText.Length : 0) / Mathf.Max(1f, charsPerSecond)));
            yield break;
        }

        PrepareTalk(talkText, fontSize);
        List<string> pages = BuildPages(talkText, fullText, fontSize);
        if (pages.Count == 0)
            pages.Add(string.Empty);

        float delay = 1f / Mathf.Max(8f, charsPerSecond);
        for (int p = 0; p < pages.Count; p++)
        {
            string page = pages[p] ?? string.Empty;
            talkText.text = string.Empty;
            for (int i = 0; i < page.Length; i++)
            {
                if (skipRequested)
                {
                    FinishSkippedLine(talkText, pages);
                    yield break;
                }

                talkText.text = page.Substring(0, i + 1);
                yield return null;
                float waited = 0f;
                while (waited < delay)
                {
                    if (skipRequested)
                    {
                        FinishSkippedLine(talkText, pages);
                        yield break;
                    }

                    waited += Time.deltaTime;
                    yield return null;
                }
            }

            if (p < pages.Count - 1)
            {
                float hold = Mathf.Max(0.35f, pageHoldSeconds);
                float held = 0f;
                while (held < hold)
                {
                    if (skipRequested)
                    {
                        FinishSkippedLine(talkText, pages);
                        yield break;
                    }

                    held += Time.deltaTime;
                    yield return null;
                }
            }
        }
    }

    static void FinishSkippedLine(TMP_Text talkText, List<string> pages)
    {
        skipRequested = false;
        lastLineSkipped = true;
        StopActiveVoices();
        if (talkText == null || pages == null || pages.Count == 0)
            return;
        talkText.text = pages[pages.Count - 1] ?? string.Empty;
    }

    public static void PrepareTalk(TMP_Text talkText, float fontSize)
    {
        if (talkText == null)
            return;

        float size = fontSize > 0.05f ? fontSize : 0.55f;
        talkText.enableAutoSizing = false;
        talkText.fontSize = size;
        talkText.fontSizeMin = size;
        talkText.fontSizeMax = size;
        talkText.textWrappingMode = TextWrappingModes.Normal;
        // Truncate for display; measure uses Overflow temporarily in Fits().
        talkText.overflowMode = TextOverflowModes.Truncate;
        talkText.alignment = TextAlignmentOptions.TopLeft;
    }

    public static List<string> BuildPages(TMP_Text talkText, string fullText, float fontSize)
    {
        List<string> pages = new List<string>();
        if (talkText == null || string.IsNullOrEmpty(fullText))
            return pages;

        PrepareTalk(talkText, fontSize);

        // Treat the whole string as continuous prose; explicit newlines still break paragraphs.
        string[] paragraphs = fullText.Replace("\r\n", "\n").Split('\n');
        string page = string.Empty;

        for (int p = 0; p < paragraphs.Length; p++)
        {
            string paragraph = paragraphs[p] ?? string.Empty;
            if (p > 0)
            {
                if (!string.IsNullOrEmpty(page))
                {
                    // Start a new page if even the first word of the next paragraph cannot join.
                    string probe = page + "\n";
                    string[] nextWords = paragraph.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    string firstWord = nextWords.Length > 0 ? nextWords[0] : string.Empty;
                    if (!string.IsNullOrEmpty(firstWord) && !Fits(talkText, probe + firstWord, fontSize))
                    {
                        pages.Add(page.TrimEnd());
                        page = string.Empty;
                    }
                    else
                    {
                        page += "\n";
                    }
                }
            }

            string[] words = paragraph.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            for (int w = 0; w < words.Length; w++)
            {
                string word = words[w];
                string candidate = string.IsNullOrEmpty(page) ? word : page + " " + word;
                if (Fits(talkText, candidate, fontSize))
                {
                    page = candidate;
                    continue;
                }

                if (!string.IsNullOrEmpty(page))
                {
                    pages.Add(page.TrimEnd());
                    page = string.Empty;
                }

                if (!Fits(talkText, word, fontSize))
                {
                    foreach (string chunk in SplitOversizedWord(talkText, word, fontSize))
                        pages.Add(chunk);
                    page = string.Empty;
                }
                else
                {
                    page = word;
                }
            }
        }

        if (!string.IsNullOrEmpty(page))
            pages.Add(page.TrimEnd());

        return pages;
    }

    public static bool Fits(TMP_Text talkText, string candidate, float fontSize)
    {
        if (talkText == null)
            return true;

        string previous = talkText.text;
        TextOverflowModes previousOverflow = talkText.overflowMode;

        talkText.enableAutoSizing = false;
        float size = fontSize > 0.05f ? fontSize : talkText.fontSize;
        talkText.fontSize = size;
        talkText.textWrappingMode = TextWrappingModes.Normal;
        // Measure with Overflow so TMP reports full preferred height (Truncate hid overflow before).
        talkText.overflowMode = TextOverflowModes.Overflow;
        talkText.text = candidate ?? string.Empty;
        talkText.ForceMeshUpdate(true);

        Rect rect = talkText.rectTransform.rect;
        float maxW = Mathf.Abs(rect.width);
        float maxH = Mathf.Abs(rect.height);
        bool overflowing = false;

        if (maxH > 0.001f)
        {
            Vector2 pref = talkText.GetPreferredValues(
                candidate ?? string.Empty,
                maxW > 0.001f ? maxW : float.PositiveInfinity,
                float.PositiveInfinity);
            if (pref.y > maxH + 0.02f)
                overflowing = true;
        }

        if (!overflowing && talkText.textInfo != null && talkText.textInfo.lineCount > 0 && maxH > 0.001f)
        {
            TMP_LineInfo first = talkText.textInfo.lineInfo[0];
            TMP_LineInfo last = talkText.textInfo.lineInfo[talkText.textInfo.lineCount - 1];
            float span = first.ascender - last.descender;
            if (span > maxH + 0.02f)
                overflowing = true;
        }

        // Fallback character budget if rect height is unavailable.
        if (maxH <= 0.001f && !string.IsNullOrEmpty(candidate) && candidate.Length > 120)
            overflowing = true;

        talkText.text = previous;
        talkText.overflowMode = previousOverflow;
        talkText.ForceMeshUpdate(true);
        return !overflowing;
    }

    static List<string> SplitOversizedWord(TMP_Text talkText, string word, float fontSize)
    {
        List<string> chunks = new List<string>();
        if (string.IsNullOrEmpty(word))
            return chunks;

        string current = string.Empty;
        for (int i = 0; i < word.Length; i++)
        {
            string next = current + word[i];
            if (Fits(talkText, next, fontSize))
            {
                current = next;
            }
            else
            {
                if (!string.IsNullOrEmpty(current))
                    chunks.Add(current);
                current = word[i].ToString();
            }
        }

        if (!string.IsNullOrEmpty(current))
            chunks.Add(current);
        return chunks;
    }
}
