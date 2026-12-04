---
name: web-conventions
description: >-
  Provides guidelines, audio/speech recognition standards, and Azerbaijani text normalization
  conventions for client-side Web Speech API integration, fuzzy matching, and date/number parsing.
  Use when implementing voice search, speech synthesis, and natural language input.
---

# Web Conventions Skill: Speech & Voice Integration

This skill establishes the conventions and runbooks for implementing speech-enabled features
in the **SkyReserve** client application using standard Web APIs.

---

## 1. Web Speech API Guidelines

1. **Speech Recognition (`webkitSpeechRecognition` / `SpeechRecognition`):**
   - Check browser support gracefully before showing voice buttons:
     `const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;`
   - If not supported, hide voice buttons or display a non-intrusive tooltip.
   - Primary language setting: `recognition.lang = 'az-AZ'`, with fallback to `en-US` or `ru-RU`.
   - Use interim results for real-time transcription feedback (`recognition.interimResults = true`).

2. **Azerbaijani Text Normalization (`cityMatcher.js`):**
   - Strip case and common Azerbaijani grammatical case suffixes (`-dan`, `-dən`, `-a`, `-ə`, `-ya`, `-yə`, `-da`, `-də`, `-nı`, `-ni`).
     * Example: *"Bakıdan"* -> *"Bakı"*, *"İstanbula"* -> *"İstanbul"*.
   - Replace alternative character representations (e.g. `e` for `ə`, `i` for `ı`, `sh` for `ş`, `ch` for `ç`).
   - Fuzzy match against airport city names and aliases using Levenshtein distance (threshold <= 2).

3. **Natural Date & Number Parsing (`dateParser.js`, `numberParser.js`):**
   - Recognize common Azerbaijani relative date phrases:
     * *"bu gün"* -> today
     * *"sabah"* -> tomorrow
     * *"birisi gün"* -> day after tomorrow
     * *"15 dekabr"*, *"gələn həftə"*
   - Parse spoken numbers:
     * *"bir", "iki", "üç", "dörd", "beş"* -> 1, 2, 3, 4, 5 passengers.

4. **Speech Synthesis (TTS - `speechSynthesis.js`):**
   - Load voices asynchronously using `speechSynthesis.onvoiceschanged`.
   - Voice fallback priority: `az-AZ` -> `tr-TR` -> `en-US`.
   - Provide a persistent toggle ("Səsli köməkçi") stored in `localStorage` so users can mute spoken announcements.
