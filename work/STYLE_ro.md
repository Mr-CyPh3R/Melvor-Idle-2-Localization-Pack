# Reguli de traducere Melvor Idle 2 → Limba Română

## Stil
- Adresare **tu** (formal corespunzător, dar în context de joc): „Ești sigur …?", „Alege …".
- Scurt și natural, ca într-un joc ţii în limba română. Butoane și titluri trebuie să fie concise.
- Majuscule: Textul care în limba engleză este COMPLET MARE rămâne tot în COMPLET MARE. Title Case se transformă în scrierea normală română.
- Numere și procente vin din substituenți (placeholders), nu se editează.
- Termeni din `work/glossary.tsv` (oficial Melvor Idle 1, EN<TAB>RO) au prioritate. În caz de nesiguranță: `grep -P "^Termen\t" work/glossary.tsv`.
- Nume de obiecte și monștri: dacă sunt în glosar, copiază exact. Altfel, traduce logic în stilul glossarului (de ex. „Iron Dagger" → „Pumnal de fier").

## Neschimbabil (verificarea în tools/build.py va eșua altfel)
- Tot ce este în `{…}` rămâne identic caracter cu caracter, de ex. `{Value:+0.##%;-#.##%}`, `{LocalContext.Item.DisplayName}`, `{0:N0}`. Ordinea în propoziție poate fi schimbată.
- Excepție: În `{Value:cond:<0?Decreased|>=0?Increased}` se pot traduce doar cuvintele după `?`: `{Value:cond:<0?Scăzut|>=0?Crescut}`.
- Etichetele BBCode `[b]`, `[/b]`, `[color=#…]`, `[img height=…]`, `[effectIcon/]`, `[ul]` etc. rămân identice și în același număr.
- Același număr de întreruperi de linie `\n`. Păstrează spațiile de la început și final.
- Textele „sparte" din sursă (de ex. `{DungeonIcon[/img]`) se copiază exact.

## Termeni principali (din Melvor Idle 1)
Woodcutting=Tăierea lemnului · Fishing=Pescuitul · Firemaking=Aprinderea focului · Cooking=Gătitul · Mining=Mineritul · Smithing=Fierăria · Thieving=Furtul · Fletching=Realizarea săgeților · Crafting=Meșteșugul · Runecrafting=Crearea runelor · Herblore=Arta plantelor · Agility=Agility · Astrology=Astrologia · Farming=Agricultura · Summoning=Invocarea · Slayer=Slayer · Slayer Coins=Monede Slayer · Attack=Atac · Strength=Forță · Defence=Apărare · Hitpoints=Puncte de viață · Ranged=Atac de la distanță · Magic=Magie · Prayer=Rugăciune · Combat=Luptă · Mastery=Măiestrie · Mastery Pool=Bazin de măiestrie · Equipment=Echipament · Shop=Magazin · Bank=Bancă · GP=PO · Level=Nivel · Ore=Minereu · Bar=Lingou · Bones=Oase · Food=Mâncare · Arrows=Săgeți · Evasion=Evitare · Damage Reduction=Reducerea daunelor · Rune Essence=Esență de rună · Golbin=Golbin · Completion Log=Jurnal de completare · Statistics=Statistici · Settings=Setări · Archaeology=Arheologie · Cartography=Cartografie · Corruption=Corupție

Nou în Melvor Idle 2 (stabilit, utilizează la fel peste tot):
Hunting=Vânătoare · Ranching=Creșterea animalelor · Animal Husbandry=Zootehnie · Beastcrafting=Meșteșugul bestiilor · Toolbelt=Centură cu unelte · Quest(s)=Quest(s) · Recipe=Rețetă · Skill=Abilitate · Experience/XP=Experiență/EP · Item=Articol · Pet=Animal de companie · Loot=Pradă · Dungeon=Temnița · Monster=Monstru · Potion=Poție · Rune=Rună · Seed=Sămânță · Logs=Lemn (Oak Logs=Lemn de gorunul) · Max Hit=Lovitură max. · Accuracy=Acuratețe · Charges=Încărcări · Modifier=Modificator · Preservation=Conservare · Mastery Guild=Ghilda meșteșugarilor · Technique=Tehnică · Aurora=Aurora · Ward=Baraj · Save=Salvare (Substantiv) / Salvează (Buton) · Melvor Cloud=Melvor Cloud · Offline Progress=Progres offline · Gamemode=Mod de joc
