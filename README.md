<p align="center"><img src="docs/icons/icon-192.png" width="96" alt="Einfuck icon"></p>

<h1 align="center">Einfuck</h1>
<p align="center"><b>Learn German vocabulary with flashcards, tests and games.</b><br>
Free and open source · works offline · Android and iPhone</p>

<p align="center">
  <a href="https://subhrajyoti10.github.io/einfuck/downloads/Einfuck.apk"><b>⬇️ Download for Android (APK)</b></a> ·
  <a href="https://subhrajyoti10.github.io/einfuck/"><b>📱 Open on iPhone / any browser</b></a>
</p>

---

## What's inside

- **About 9,300 cards** for levels A1 to B2: 7 lessons each for A1, A2 and B1, plus Goethe/telc word lists for A1–B2 (about 3,800 extra words), split into nouns, verbs, adjectives, other words, phrases, and article/plural drills (der/die/das).
- **Bonus words:** 88 extra words with a short explanation on each card: words missed from the lessons, Austrian and Swiss German words with their standard German equivalents, and alternative spellings.
- **Study modes:** Flashcards, Learn (adaptive multiple choice and typing), Test (scored quiz).
- **Games:** Match, Word Rain and Memory.
- **Meanings in 12 languages:** English, Spanish, French, Italian, Portuguese, Dutch, Turkish, Arabic, Hindi, Bengali, Japanese and Chinese, each read aloud in its own voice.
- **German pronunciation** for every word. Article cards are read as the full noun with its plural ("der Anfang, die Anfänge").
- **Your own decks:** create, edit, import and export decks (JSON).
- **Offline:** everything runs on the device. No account, no ads, no tracking.

## Install

### Android
1. On your phone, download [Einfuck.apk](https://subhrajyoti10.github.io/einfuck/downloads/Einfuck.apk).
2. Open it. If Android asks, allow installing apps from your browser or file manager.
3. For read-aloud, make sure **Speech Services by Google** is installed. Missing voices download automatically the first time they're used.

### iPhone and iPad
1. Open **https://subhrajyoti10.github.io/einfuck/** in **Safari**.
2. Tap **Share › Add to Home Screen**.
3. Open Einfuck from your Home Screen. It runs full-screen and works offline after the first visit.

Missing voices can be downloaded in *Settings › Accessibility › Spoken Content › Voices*.

### Computer
Open **https://subhrajyoti10.github.io/einfuck/** in any modern browser. Chrome and Edge can also install it as an app.

## Project layout

```
docs/                 The app itself (also served by GitHub Pages)
  index.html          The whole app: HTML, CSS and JavaScript in one file
  library.js          Built-in course decks (window.RECALL_LIBRARY)
  translations.js     Meanings in 11 more languages (window.RECALL_TR)
  sw.js, manifest.webmanifest, icons/   Offline support and Home Screen install
  downloads/          The Android APK
android/              Android wrapper (.NET for Android, WebView + native text-to-speech)
decks/                The course decks as JSON files you can import or edit
```

## Modify it

### The web app (iPhone and browser)
No build step is needed. Edit the files in `docs/` and open them through any local web server, for example:

```
cd docs
python -m http.server 8000
```

Then visit http://localhost:8000. After changing files, bump `VERSION` in `docs/sw.js` so installed copies pick up the update.

- **Add or change course decks:** edit `docs/library.js`, or import a JSON file from `decks/` with the app's **Import** button.
- **Add a meaning language:** add its code to `langs` in `docs/translations.js` and a translation to every entry, then add it to `MEANINGS` in `index.html` with a voice code (for example `["ko","Korean","ko-KR"]`).

### The Android app
Requirements: the [.NET SDK](https://dotnet.microsoft.com/download) (version 11 or later) with the Android workload (`dotnet workload install android`), the Android SDK and a JDK 21. Visual Studio with ".NET Multi-platform App UI development" installs all of them.

```
cd android
dotnet build -c Release
```

The APK is written to `android/bin/Release/net11.0-android/`. The Android app bundles the files from `docs/`, so web changes are included automatically.

**Signing:** without extra setup, builds use a debug key. To sign with your own key, create a keystore and an `android/signing.props` file:

```xml
<Project>
  <PropertyGroup>
    <AndroidSigningKeyStore>my.keystore</AndroidSigningKeyStore>
    <AndroidSigningKeyAlias>myalias</AndroidSigningKeyAlias>
    <AndroidSigningStorePass>…</AndroidSigningStorePass>
    <AndroidSigningKeyPass>…</AndroidSigningKeyPass>
  </PropertyGroup>
</Project>
```

`signing.props` and keystores are ignored by git, so never commit them. An APK signed with a different key can't update the official one: uninstall it first.

## Contributing

Fixes, new decks, translation improvements and new languages are welcome. Open an issue or a pull request.

Many translations were produced in bulk and may be imperfect, especially for long or idiomatic phrases. Corrections are very welcome.

## License

[MIT](LICENSE): free to use, change and share, including in your own apps, as long as the copyright notice stays.
