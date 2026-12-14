[Italiano](Lingue-e-traduzioni) · **English**

# Languages and translations

## Switching language
Menu **⋯ → Lingua / Language**: **Automatic (Windows language)**, **Italiano**, **English** and any other available languages. The language changes **immediately**, without restarting: the model, chat, undo/redo, attachments and the request you were typing are kept. While the assistant is working or a slice is running, wait for it to finish.

The installer also uses the language chosen in the app (or the Windows one).

The assistant answers in the language you write in, whatever the interface language.

## Adding a language
Italian and English are in the code; other languages are text files in the `lang` folder of the [repository](https://github.com/corbolma/Corbol3D/tree/main/lang), embedded into the exe and the installer at build time. No programming needed.

1. Copy `lang\_template.txt` to `lang\<code>.txt`, with the Windows language code: `de.txt`, `fr.txt`, `es.txt`, `pt-BR.txt`...
2. On the first line write the language name in the language itself: `language = Deutsch`
3. Write each translation after ` = `:
   ```
   New = Neu
   built in {0:0.0} s = erstellt in {0:0.0} s
   ```
4. Run `powershell -ExecutionPolicy Bypass -File lang-check.ps1` to see what is missing, then `build.bat` and try it.

Rules:
- the text on the left (English) is the key: do not change it
- keep placeholders `{0}`, `{1}` (with their format too, like `{0:0.0}`) and line breaks written as `\n`
- an empty or missing line stays in English
- lines starting with `#` are comments; save as UTF-8
- button texts must stay short

Translations are welcome as pull requests.

## Keeping translations up to date
When texts change in the code, `lang-check.ps1` regenerates `_template.txt` and, for each language, lists the **missing** texts, the **obsolete** ones and wrong **placeholders**.
