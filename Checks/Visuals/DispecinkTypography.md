# Titulní sazba Bílého koně

Titulní wordmark a velký nadpis kapitoly v kompaktním atlasu používají **Unbounded ExtraBold 800**: [zdroj](https://github.com/google/fonts/tree/main/ofl/unbounded), [SIL OFL 1.1](../../District/Assets/Resources/Dispecink/unbounded-OFL.txt). Z variabilního originálu je statický řez pro Unity, bez změny obrysů při této váze:

```sh
python3 -m fontTools.varLib.instancer 'Unbounded[wght].ttf' wght=800 --update-name-table -o Unbounded_800ExtraBold.ttf
```

Herní HUD, menu a drobná nápověda drží existující textové řezy. Velký nápis se změří a zmenší podle dostupné šířky. `-shellCheck` ověřuje načtení českých znaků a že se Vojtova rekvizita nepřebírá ze samostatných světelných terčů. Drobné optické chyby a okrajové souběhy se ověřují nativním oknem, nikoli výstupem kamery v batch režimu.
