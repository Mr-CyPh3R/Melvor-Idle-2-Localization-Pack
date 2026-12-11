# Pravidla překladu Melvor Idle 2 → čeština

Melvor Idle 1 nemá českou verzi, takže neexistuje oficiální glosář. Níže uvedené termíny jsou závazné všude. Nové názvy se dopisují na konec (oddíl „Sjednocené názvy“).

## Styl
- Hráči **tykáme**, jak je v českých hrách běžné: „Opravdu chceš…?“, „Vyber…“.
- **Genderově neutrálně** (hráč i [Companion Name] může být kdokoli). Česká minulá příčestí mají rod, proto:
  - místo „Získal jsi“/„Získala jsi“ piš „Získáno“, „Získáváš“, „Nyní máš“, „Tvoje úroveň stoupla“;
  - místo „Jsi si jistý?“ piš „Opravdu chceš…?“, místo „Jsi připraven“ piš „Vše je připraveno“ nebo „Chceš začít?“;
  - o [Companion Name] nepiš „on“/„ona“ ani tvary typu „šel“/„šla“; přestavěj větu (přítomný čas, jméno místo zájmena, „Podle [Companion Name]…“).
  - Postavy s pevným rodem v originále („he“, „she“) si ho ponechávají.
- Přirozená, stručná herní čeština. Tlačítka a nadpisy krátké, bez tečky na konci. Tlačítka v infinitivu nebo rozkazovacím způsobu, jednotně v rámci jedné obrazovky („Uložit“, „Zrušit“, „Potvrdit“).
- Velká písmena: jen první slovo a vlastní jména („Bronzový meč“, „Lektvar dřevorubectví“). Anglický Title Case se do češtiny nepřenáší. Text psaný VELKÝMI PÍSMENY zůstává velkými písmeny. Názvy dovedností vždy s velkým písmenem, i uprostřed věty („úroveň Dřevorubectví“); ve složených názvech předmětů malé („Lektvar dřevorubectví“).
- Uvozovky „…“. Procenta bez mezery („20%“), jak je v originále.
- **Žádné pomlčky** (– —) jako interpunkce; místo nich čárka, dvojtečka nebo závorka. Spojovník ve složeninách („červeno-zelený“) je povolen.
- Čas: „{0} ago“ = „{0} zpět“, „{0} remaining“ = „zbývá {0}“, „in {0}“ = „za {0}“. Do `{0}` hra dosadí „5 minut“, „1 hodina“ (1. pád), proto věty stav tak, aby pád seděl.
- Vkládané názvy (`{EnemyName}`, `{EntityName}`, `{ItemName}` …) jsou vždy v 1. pádě. Věty stav tak, aby se nemusely skloňovat: „Poraz nepřítele: {EnemyName}“, „v oblasti {EntityName}“, „Předmět {ItemName} získán“.
- Překládej smysl, ne slova. Přečti celou větu, podívej se na ctx a hint (kde se text ve hře zobrazuje) a napiš ji tak, jak by ji napsal český lokalizátor. Nic nevynechávej a nic nepřidávej.
- Žádná anglická slova v překladu (výjimky: placeholdery, Melvor Cloud, RuneScape, vlastní jména míst a postav bez významu).
- Jména míst a postav bez významu zůstávají (Azamire, Clearwater, Stoneway, Talm, Gol). Popisná jména překládáme (Misty Thicket=Mlžná houština). Vždy nejdřív zkontroluj, zda už název není přeložen ve `work/cs/*.json`.
- Stejný anglický název = stejný překlad všude.

## Nedotknutelné (jinak `python -X utf8 tools/build.py --lang cs --check` hlásí chybu)
- Vše ve `{…}` zůstává znak po znaku, např. `{Value:+0.##%;-#.##%}`, `{LocalContext.Item.DisplayName}`, `{0:N0}`. Pořadí ve větě se smí změnit.
- Výjimka: v `{Value:cond:<0?Decreased|>=0?Increased}` se překládají jen slova za `?`: `{Value:cond:<0?Snížení|>=0?Zvýšení}`.
- BBCode tagy `[b]`, `[/b]`, `[color=#…]`, `[img height=…]`, `[effectIcon/]`, `[ul]` atd.: identické a ve stejném počtu.
- `[Companion Name]`, `[Icon]`, `[seconds]`, `[pixels]`, `[Sighting]`, `[Observation]` a další slova v hranatých závorkách jsou značky hry: nepřekládat.
- Stejný počet `\n`. Mezery na začátku a na konci zůstávají.
- Poškozené zdrojové texty (např. `{DungeonIcon[/img]`): kopírovat tak, jak jsou.

## Množné číslo: tři tvary
Každá položka s `en_plural` má **tři** tvary: `["1", "2-4", "0 a 5+"]`.
- Tvar 0: přesně 1 („1 sekunda“, „Bronzový slitek“).
- Tvar 1: 2, 3, 4 („2 sekundy“, „Bronzové slitky“); je to i běžný 1. pád množného čísla.
- Tvar 2: 0, 5 a více („5 sekund“, „Bronzových slitků“), 2. pád množného čísla.
- Názvy (ctx `PluralName`): `["Bronzový slitek", "Bronzové slitky", "Bronzových slitků"]`, `["Kost", "Kosti", "Kostí"]`.
- Tvar 0 odpovídá `en`, tvary 1 a 2 odpovídají `en_plural` (stejné placeholdery jako příslušný anglický text).
- Když číslo v textu nestojí (např. „Lasts until attacked {0:N0} more time.“), tvary se přesto liší slovem za číslem: `["… ještě {0:N0} krát.", "… ještě {0:N0} krát.", "… ještě {0:N0} krát."]` nebo přestavěná věta („Zbývající útoky: {0:N0}.“).
- Kratší časy (id 10542 „--h --m --s“) = „-- h -- min -- s“ (jinak skript ve hře nepřevede „1m 9s“).

## Dovednosti (závazné)
Woodcutting=Dřevorubectví · Fishing=Rybaření · Firemaking=Rozdělávání ohně · Cooking=Vaření · Mining=Hornictví · Smithing=Kovářství · Thieving=Zlodějství · Fletching=Lukařství · Crafting=Řemeslo · Runecrafting=Výroba run · Herblore=Bylinkářství · Agility=Hbitost · Astrology=Astrologie · Farming=Zemědělství · Summoning=Vyvolávání · Slayer=Lovec nestvůr · Hunting=Lov · Ranching=Chov · Beastcrafting=Zpracování zvěře · Archaeology=Archeologie · Cartography=Kartografie · Construction=Stavitelství · Enchantment=Očarovávání · Attack=Útok · Strength=Síla · Defence=Obrana · Hitpoints=Životy · Ranged=Střelba · Magic=Magie · Prayer=Modlitba

## Boj a statistiky (závazné)
Combat=Boj · Melee=Boj zblízka · HP=ŽB · Max Hit=Max. zásah · Accuracy=Přesnost · Accuracy Rating=Hodnocení přesnosti · Evasion=Úhyb · Evasion Rating=Hodnocení úhybu · Damage=Poškození · Damage Reduction=Snížení poškození · Damage Taken=Utržené poškození · Lifesteal=Vysávání života · Special Attack=Speciální útok · Stun=Omráčení · Poison=Jed · Burn=Popálení · Interval=Interval · Chance=Šance · Stance=Postoj · Combat Style=Bojový styl · Ward=Bariéra · Protection=Ochrana · Stealth=Plížení · Enemy=Nepřítel · Monster=Netvor · Boss=Boss · Dungeon=Kobka · Area=Oblast · Slayer Task=Úkol lovce nestvůr · Slayer Coins=Mince lovce nestvůr · Prayer Points=Body modlitby · Set Bonus=Bonus sady · Turn=Tah · Stack=Vrstva · Charges=Náboje · Modifier=Modifikátor · Critical Hit=Kritický zásah · Spell=Kouzlo · Spell Book=Kniha kouzel · Stab=Bodnutí · Slash=Seknutí · Crush=Drcení · Block=Blok · Blind=Oslepení · Rage=Zuřivost · Resistance=Odolnost · Ammo=Střelivo

## Rozhraní a obecné (závazné)
Experience/XP=Zkušenosti/ZK · Level=Úroveň · Skill=Dovednost · Mastery=Mistrovství · Mastery Pool=Fond mistrovství · Mastery Guild=Cech mistrovství · Bank=Banka · Bank Space=Místo v bance · Shop=Obchod · Equipment=Vybavení · Inventory=Inventář · Item=Předmět · Items=Předměty · Quest=Mise · Task=Úkol · Recipe=Recept · Pet=Mazlíček · Loot=Kořist · Upgrade=Vylepšit · Unlock=Odemknout · Locked=Zamčeno · Cancel=Zrušit · Confirm=Potvrdit · Settings=Nastavení · Options=Možnosti · Statistics=Statistiky · Completion Log=Deník dokončení · Language=Jazyk · Load=Načíst · Save=Uložit (podstatné jméno: Uložená hra) · Offline Progress=Postup offline · Gamemode=Herní režim · GP=zl · Gold=Zlato · Currency=Měna · Melvor Cloud=Melvor Cloud · Toolbelt=Opasek na nástroje · Technique=Technika · Preservation=Zachování · Output Doubling=Zdvojení výroby · Input Preservation=Zachování surovin · Obstacle=Překážka · Agility Course=Překážková dráha · Course=Dráha · Shortcut=Zkratka · Agility Marks=Značky hbitosti · Animal Husbandry=Péče o zvířata · Enclosure=Ohrada · Ranch=Ranč · Happiness=Spokojenost · Satisfaction=Uspokojení · Hunger=Hlad · Comfort=Pohodlí · Treats=Pamlsky · Aurora=Polární záře · Golbin=Golbin · Knowledge=Znalosti · Junk=Haraburdí · Proficiency=Zběhlost · Node=Uzel · Major Node=Hlavní uzel · Minor Node=Vedlejší uzel · Imbuement=Napuštění · Codex=Kodex · Event Log=Deník událostí · Stage=Fáze · Milestone=Milník · Tier=Stupeň · Slot=Pozice · Loadout=Sestava · Difficulty=Obtížnost · Trigger=Spouštěč · Event=Událost · Element=Živel · Fishing Spot=Loviště · Bonfire=Táborák · Bury=Zakopat · Tracking=Stopování · Trapping=Kladení pastí · Surveying=Průzkum terénu · Trap=Past · Rare Species=Vzácný druh · Fortune=Štěstí · Power Rating=Hodnocení síly · Protection Rating=Hodnocení ochrany · Light=Světlo · Slayer Master=Mistr lovců nestvůr · Demo=Demo
Zkratky: K/M/B/T = tis./mil./mld./bil.; XP/hr = ZK/h; „Quest - X“ = „Mise: X“; „Act 2 - X“ = „2. dějství: X“.

## Předměty a materiály (závazné)
Ore=Ruda · Bar=Slitek · Logs=Polena · Coal=Uhlí · Charcoal=Dřevěné uhlí · Bones=Kosti · Food=Jídlo · Fish=Ryba · Seed=Semena · Herb=Bylina · Potion=Lektvar · Rune=Runa · Rune Essence=Runová esence · Arrows=Šípy · Bolts=Šipky · Boomerangs=Bumerangy · Bait=Návnada · Compost=Kompost · Bird Nest=Ptačí hnízdo · Sword=Meč · Dagger=Dýka · Axe=Sekera · Battleaxe=Bitevní sekera · Pickaxe=Krumpáč · Fishing Rod=Rybářský prut · Bow=Luk · Crossbow=Kuše · Staff=Hůl · Wand=Hůlka · Shield=Štít · Helmet=Přilba · Armour=Zbroj · Scimitar=Šavle · Platebody=Plátová zbroj · Platelegs=Plátové nohavice · 2H Sword=Obouruční meč · Greatsword=Velký meč · Javelin=Oštěp · Spear=Kopí · Arrowtips=Hroty šípů · Arrow Shaft=Násady šípů · Battlestaff=Bitevní hůl · Vambraces=Nátepníky · Cowl=Kápě · Chaps=Kožené nohavice · Cape=Pláštěnka · Cloak=Plášť · Leather=Usně · Mallet=Palice · Anvil=Kovadlina · Telescope=Dalekohled · Snare=Oko
Bronze=Bronzový · Iron=Železný · Steel=Ocelový · Mithril=Mithrilový · Adamant=Adamantový · Rune (materiál)=Runový · Dragon=Dračí · Copper=Měděný · Stone=Kamenný · Normal=Obyčejný · Oak=Dubový · Willow=Vrbový · Maple=Javorový · Yew=Tisový · Redwood=Sekvojový
Pravidla názvů: přídavné jméno materiálu se shoduje s rodem („Bronzový meč“, „Bronzová přilba“, „Bronzové šípy“, „Bronzový slitek“, „Železná ruda“, „Dubová polena“). Lektvary: „Lektvar + dovednost ve 2. pádě“ („Lektvar rybaření“, „Super lektvar hornictví“). Runy: „Runa + 2. pád“ („Runa vzduchu“). Materiály bez přídavného jména (Dawnsteel, Meteorite …): podstatné jméno za názvem ve 2. pádě („Plátová zbroj z oceli úsvitu“).

## Sjednocené názvy (doplňovat po každém kole)
Kolo 1 (balíčky 000 až 023):
Log=Poleno („Dubové poleno / Dubová polena / Dubových polen“) · Teak=Teakový · Mahogany=Mahagonový · Magic (dřevo)=Magický · Hard Oak=z tvrdého dubu · Tree Seed=„Semena + 2. pád“ („Semena dubu“) · Raw=Syrový (ryby životné: „Syrový pstruh / Syroví pstruzi / Syrových pstruhů“) · Glowfin=Zářoploutvec · Uncut=Nebroušený · Topaz=Topaz · Sapphire=Safír · Ruby=Rubín · Emerald=Smaragd · Diamond=Diamant · Jadestone=Nefrit · Ring/Amulet: „Stříbrný prsten se safírem“
Adamantite/Runite/Dragonite=Adamantitový/Runitový/Dragonitový (ruda, slitek) · Dawnsteel=ocel úsvitu („Slitek oceli úsvitu“) · Meteorite=z meteoritu · Refined Meteorite=z rafinovaného meteoritu · Ironsteel=ze železooceli · Dragonrune=z dračí runy · Dracolith=drakolitový · Blackstone=z černého kamene · Toadskin=ze žabí kůže · Antler=Paroží · Hard/Studded Leather=z tvrdé/pobité kůže · Chainmail=Kroužkový · Dragonhide=z dračí kůže · Storm=bouřný (zvířata, dračí kůže)
Defender=Obránce · Crossbow Head=Hlavice kuše · Spear Head=Hrot kopí · Gloves=Rukavice · Boots=Boty · Bottoms=Kalhoty · Robes=Róba · Body=Zbroj · Headwear=Pokrývka hlavy · Gear (sada)=Výstroj · Fists=Pěsti · Charm=Talisman · Scarecrow=Strašák · Utility=Pomůcka · Catalyst=Katalyzátor · Sightings Log=Deník pozorování
Basic/Reinforced/Fortified=Základní/Zesílený/Zpevněný · Novice/Intermediate/Elite=Začátečnický/Tovaryšský/Elitní · Light/Swift/Graceful=Lehký/Mrštný/Ladný · Gilded=Pozlacený · Mystic=Mystický · Fury=Zuřivý · Wizard=Čarodějnický · Elemental=Živelný · Spectre=Přízračný · Phantom=Fantomový · Mageshield=Mágský štít · Beastslayer=Přemožitel šelem
Snare=Oko · Net=Síť · Pitfall Trap=Jámová past · Spirit Box=Schránka na duchy · Glass Jar=Skleněná nádoba · Lure=Vábnička · Thug=Grázl · Rancher=Chovatel · Treant=Stromovec · Wyvern=Wyverna · Wurm=Červ · Murkwood=Šerohvozd · Abyssal Vault=Hlubinný trezor · Torag Grounds=Toragská loviště · Starblight=Hvězdná zhouba · Nightreed=Noční rákos
Kouzla: Strike/Bolt/Blast/Wave/Surge=Úder/Střela/Výbuch/Vlna/Příval + živel ve 2. pádě („Úder vzduchu“) · Sting=Žahnutí · Life Drain=Odčerpání života · Gold Pieces=Zlaté mince · Slayer Coins (zkratka SC)=MLN
Cech mistrovství: „Dovednost: hodnost N“; tituly Učeň/Tovaryš/Zkušený/Ostřílený/Elitní + povolání (mužský tvar jako titul); kategorie Začátečnická, Snadná, Zdatná, Středně těžká, Těžká, Expertní · Toolbelt: „Dovednost: přilba / trup / nohy / boty / rukavice / nástroj / lektvar / pomůcka 1 / pláštěnka“
Dráhy hbitosti: Climb/Jump/Evade/Balance/Rappell/Arena=Šplh/Skok/Úhyb/Rovnováha/Slanění/Aréna; překážky „Šplh 3: pokročilá překážka 1“ · Modifikátory: „in {Entity}“ = „v dovednosti {…}“, „only for {Recipe}“ = „, pouze pro: {…}“, cond slova uprostřed věty malým písmenem („snížení|zvýšení“)
Ponecháno: (u), (c), P1-A; jména mazlíčků (Ash) a bylin (Penril, Mantalyme) beze změny · Blackstone Gauntlet: kobka „Černokamenná zkouška“, předmět „Kovaná rukavice z černého kamene“ (záměrně)
