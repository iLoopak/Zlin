# Obchodní dům: přízemní informace

První pult vlevo je v kontrolním záběru `02-obchodni-hala` jen pravoúhlý blok s pěti podobnými destičkami. Měníme právě tento první čitelný kus přízemí, ne celé obchodní podlaží.

- Zaoblený svislý smaltovaný plech navazuje na mosaznou a dubovou hranu. Pod deskou je světelná linka, na ní dvě odlišné pracovní plochy: psací podložka se složkami a vyvýšený plán dvou obchodních podlaží. Přibyl drobný stojan na letáky a zapuštěná stolní lampa. Nápisy jsou přímo v meshi a jsou čitelné shora z obou stran; nepoužívají žádnou reálnou značku.
- Zapracovaný pás **INFORMACE** je na už existující rovné podlaze, za vstupním náběhem. Není to nová výzva k interakci ani překážka. Nový tvar a veškeré vystavené věci zůstávají uvnitř dosavadní uzavřené kolize pultu **4,20 × 1,49 m**. Prostor za pultem, sousední obchody, schody, ochoz a veřejný vstup se nemění. Horní kanceláře, hotel a wellness zůstávají neveřejné.
- Skutečný asset vytvořený v Blenderu je 319 468 bajtů a 3 624 trojúhelníků. Přičte se pouze výška stávající podlahy a mesh splyne s původní várkou geometrie přízemí. Bez nového rendereru, dynamického světla, textury nebo materiálu; jemný odraz využívá původní dávku světelných skvrn. Obrys a návaznost na hru vycházejí z existující fikční dispozice, nikoli z plánů skutečných nájemců.

## Test

```sh
blender -b --factory-startup --python-exit-code 1 --python Data/DepartmentArt/reception.py -- \
  --blend Build/DepartmentArt/recepce.blend
python3 Data/DepartmentArt/check.py
./build.command
./check.command obchodni-dum-info-pred 1440 900 -departmentCheck -departmentArtBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command obchodni-dum-info-po 1440 900 -departmentCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
```

Porovnej `02-obchodni-hala` a `02b-informace-z-opacne-strany` s tímtéž světlem a herním objektivem. Ve druhém záběru má být čitelný náklon informační tabulky, před pultem volný průchod. `-departmentArtBase` vrátí pouze předchozí pult a jeho ozdoby. Při chybějícím či nečitelném souboru zůstává původní pult jako náhradní řešení.

Pythonová kontrola skutečného ZCK1 ověřuje geometrický rozsah, normály, použití vrcholů, rozpočet, všechny části pultu uvnitř existující kolize a podlahové motivy do 40 mm. Test s reálným čtečem ZCK1 a pohybovou logikou v .NET 8 bez grafiky prošel před i po, včetně průchodu za oběma konci pultu, schodů, ochozu, odchodu a návratu do kavárny. Všechny pozice kontrolních záběrů a hash herních kolizí shodné. Blender porovnání používá stejnou usazenou geometrii hráčovy kamery, ale zjednodušeného figuranta, osvětlení a okolí; není to herní screenshot. Ověření materiálů Unity/Metal je samostatný krok.
