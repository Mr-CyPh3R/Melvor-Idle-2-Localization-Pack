# Regole di traduzione Melvor Idle 2 → italiano

I termini qui sotto sono vincolanti ovunque. Dove possibile vengono dalla traduzione italiana ufficiale di Melvor Idle 1 (`source/mi1_it.json`); dove MI1 è incoerente o il termine non esiste, la scelta è indicata con «(scelta)». I nuovi nomi si aggiungono in fondo (sezione «Nomi unificati»).

## Stile
- Al giocatore si dà del **tu**, come è normale nei giochi italiani: «Vuoi davvero…?», «Seleziona…», «Hai ottenuto…».
- **Linguaggio neutro rispetto al genere** (il giocatore e [Companion Name] possono essere chiunque). In italiano aggettivi e participi con *essere* si accordano al genere, quindi:
  - niente «Sei pronto/pronta», «Sei sicuro/sicura?», «Sei stato/stata», «Benvenuto/Benvenuta»; scrivi «Vuoi iniziare?», «Vuoi davvero…?», «Hai…» (il participio con *avere* non cambia: «Hai ottenuto», «Hai raggiunto»), «Ti diamo il benvenuto», «Tutto è pronto»;
  - preferisci forme impersonali o nominali: «Oggetto ottenuto», «Livello raggiunto», «Il tuo livello è salito»;
  - per [Companion Name] niente «lui/lei», «lo/la», «gli/le», né aggettivi o participi accordati («è andato/andata», «stanco/stanca»); ripeti il nome, usa il presente o riformula («Secondo [Companion Name]…», «Parla con [Companion Name]»);
  - i personaggi con genere fisso nell'originale («he», «she») lo mantengono.
- Italiano di gioco naturale e conciso. Pulsanti e titoli brevi, senza punto finale. Pulsanti all'imperativo o all'infinito, in modo uniforme nella stessa schermata («Salva», «Annulla», «Conferma»).
- Maiuscole all'italiana: solo la prima parola e i nomi propri («Spada di bronzo», «Pozione del taglio della legna»). Il Title Case inglese non si porta in italiano. Il testo in MAIUSCOLO resta in maiuscolo. I nomi delle abilità hanno sempre la maiuscola, anche a metà frase («livello di Taglio della legna»); nei nomi composti degli oggetti vanno in minuscolo («Pozione del taglio della legna»).
- Virgolette: sempre «…» (anche dove l'inglese usa "…"). Le percentuali senza spazio («20%»), come nell'originale. Decimali con la virgola solo dove il numero è scritto nel testo; i segnaposto restano invariati.
- **Nessun trattino lungo o medio** (– —) come punteggiatura; al loro posto virgola, due punti o parentesi. Il trattino nelle parole composte («rosso-verde») è ammesso.
- Tempo: «{0} ago» = «{0} fa», «{0} remaining» = «Tempo rimanente: {0}» (così non serve accordare «rimanente/rimanenti»), «in {0}» = «tra {0}». In `{0}` il gioco inserisce «5 minuti», «1 ora».
- I nomi inseriti (`{EnemyName}`, `{EntityName}`, `{ItemName}` …) arrivano senza articolo e con genere sconosciuto. Costruisci la frase in modo che non servano articoli né preposizioni articolate: «Sconfiggi il nemico: {EnemyName}», «nell'area {EntityName}», «Oggetto ottenuto: {ItemName}». Non scrivere «il {ItemName}», «del {EnemyName}».
- Traduci il senso, non le parole. Leggi tutta la frase, guarda ctx e hint (dove appare il testo nel gioco) e scrivila come la scriverebbe un localizzatore italiano. Non omettere e non aggiungere nulla.
- Nessuna parola inglese nella traduzione (eccezioni: segnaposto, Melvor Cloud, RuneScape, nomi propri di luoghi e personaggi senza significato, e i termini già usati dalla traduzione ufficiale di MI1: Boss, Dungeon, Slot, Golbin, Demo).
- I nomi di luoghi e personaggi senza significato restano (Azamire, Clearwater, Stoneway, Talm, Gol). I nomi descrittivi si traducono (Misty Thicket=Boscaglia nebbiosa). Controlla sempre prima se il nome è già tradotto in `work/it/*.json`.
- Stesso nome inglese = stessa traduzione ovunque.

## Intoccabili (altrimenti `python -X utf8 tools/build.py --lang it --check` segnala un errore)
- Tutto ciò che sta tra `{…}` resta identico carattere per carattere, per es. `{Value:+0.##%;-#.##%}`, `{LocalContext.Item.DisplayName}`, `{0:N0}`. L'ordine nella frase può cambiare.
- Eccezione: in `{Value:cond:<0?Decreased|>=0?Increased}` si traducono solo le parole dopo `?`: `{Value:cond:<0?Riduzione|>=0?Aumento}`.
- Tag BBCode `[b]`, `[/b]`, `[color=#…]`, `[img height=…]`, `[effectIcon/]`, `[ul]` ecc.: identici e nello stesso numero.
- `[Companion Name]`, `[Icon]`, `[seconds]`, `[pixels]`, `[Sighting]`, `[Observation]` e le altre parole tra parentesi quadre sono marcatori del gioco: non tradurli.
- Stesso numero di `\n`. Gli spazi all'inizio e alla fine restano.
- Testi sorgente rovinati (per es. `{DungeonIcon[/img]`): copiali così come sono.

## Plurale: due forme
Ogni voce con `en_plural` ha **due** forme: `["1", "altri"]`.
- Forma 0: esattamente 1 («1 secondo», «Barra di bronzo»).
- Forma 1: 0, 2 e oltre («0 secondi», «5 secondi», «Barre di bronzo»).
- Nomi (ctx `PluralName`): `["Barra di bronzo", "Barre di bronzo"]`, `["Osso", "Ossa"]`, `["Tronco di quercia", "Tronchi di quercia"]`.
- La forma 0 corrisponde a `en`, la forma 1 a `en_plural` (stessi segnaposto del rispettivo testo inglese).
- Se nel testo il numero non compare (per es. «Lasts until attacked {0:N0} more time.»), le forme si distinguono comunque per la parola dopo il numero: `["Dura finché non subisci ancora {0:N0} attacco.", "Dura finché non subisci ancora {0:N0} attacchi."]`, oppure riformula («Attacchi rimanenti: {0:N0}.»).
- Tempi brevi (id 10542 «--h --m --s») = «-- h -- min -- s» (altrimenti lo script nel gioco non converte «1m 9s»). Giorni abbreviati: «g».

## Abilità (vincolante)
Woodcutting=Taglio della legna · Fishing=Pesca · Firemaking=Accensione del fuoco · Cooking=Cucina · Mining=Estrazione · Smithing=Forgiatura · Thieving=Furto · Fletching=Costruzione di frecce · Crafting=Creazione · Runecrafting=Creazione di rune · Herblore=Erbalismo · Agility=Agilità · Astrology=Astrologia · Farming=Coltivazione · Summoning=Evocazione · Slayer=Sterminatore · Hunting=Caccia (scelta) · Ranching=Allevamento (scelta) · Beastcrafting=Lavorazione animale (scelta) · Archaeology=Archeologia · Cartography=Cartografia · Construction=Costruzione (scelta) · Enchantment=Incantamento (scelta) · Attack=Attacco · Strength=Forza · Defence=Difesa · Hitpoints=Punti ferita · Ranged=A distanza · Magic=Magia · Prayer=Preghiera

## Combattimento e statistiche (vincolante)
Combat=Combattimento · Melee=Corpo a corpo · HP=PF · Max Hit=Colpo massimo · Accuracy=Precisione · Accuracy Rating=Grado di precisione · Evasion=Elusione · Evasion Rating=Grado di elusione · Damage=Danni · Damage Reduction=Riduzione dei danni · Damage Taken=Danni subiti · Lifesteal=Rubavita · Special Attack=Attacco speciale · Stun=Stordimento · Poison=Veleno · Burn=Bruciatura · Interval=Intervallo · Chance=Probabilità · Stance=Postura (scelta) · Combat Style=Stile di combattimento (scelta, MI1: Attack Style=Stile d'attacco) · Ward=Barriera (scelta) · Protection=Protezione · Stealth=Furtività · Enemy=Nemico · Monster=Mostro · Boss=Boss · Dungeon=Dungeon · Area=Area · Slayer Task=Incarico sterminatore (scelta, MI1: Missione sterminatore) · Slayer Coins=Monete sterminatore · Prayer Points=Punti preghiera · Set Bonus=Bonus del set (scelta) · Turn=Turno · Stack=Accumulo (scelta) · Charges=Cariche · Modifier=Modificatore · Critical Hit=Colpo critico · Spell=Incantesimo · Spell Book=Libro degli incantesimi · Stab=Pugnalata · Slash=Fendente · Crush=Sbriciolamento · Block=Parata · Blind=Accecamento (scelta) · Rage=Rabbia · Resistance=Resistenza · Ammo=Munizioni

## Interfaccia e generale (vincolante)
Experience/XP=Esperienza/PE · Level=Livello · Skill=Abilità · Mastery=Maestria · Mastery Pool=Fonte della maestria · Mastery Guild=Gilda della maestria (scelta) · Bank=Banca · Bank Space=Spazi banca · Shop=Negozio · Equipment=Equipaggiamento · Inventory=Inventario · Item=Oggetto · Items=Oggetti · Quest=Missione (scelta) · Task=Incarico (scelta, MI1: Missione) · Recipe=Ricetta · Pet=Animaletto · Loot=Bottino · Upgrade=Potenzia (sostantivo: Potenziamento) · Unlock=Sblocca · Locked=Bloccato · Cancel=Annulla · Confirm=Conferma · Settings=Impostazioni · Options=Opzioni · Statistics=Statistiche · Completion Log=Registro di completamento · Language=Lingua · Load=Carica · Save=Salva (sostantivo: Salvataggio) · Offline Progress=Progressi offline · Gamemode=Modalità di gioco · GP=pezzi d'oro · Gold=Oro · Currency=Valuta · Melvor Cloud=Melvor Cloud · Toolbelt=Cintura degli attrezzi (scelta) · Technique=Tecnica · Preservation=Conservazione · Output Doubling=Raddoppio della produzione · Input Preservation=Conservazione delle risorse · Obstacle=Ostacolo · Agility Course=Percorso agilità · Course=Percorso · Shortcut=Scorciatoia · Agility Marks=Marchi dell'agilità · Animal Husbandry=Cura degli animali · Enclosure=Recinto · Ranch=Fattoria · Happiness=Felicità · Satisfaction=Soddisfazione · Hunger=Fame · Comfort=Comodità · Treats=Leccornie · Aurora=Aurora polare · Golbin=Golbin · Knowledge=Conoscenza · Junk=Scarti · Proficiency=Competenza · Node=Nodo · Major Node=Nodo maggiore · Minor Node=Nodo minore · Imbuement=Infusione · Codex=Codice · Event Log=Registro eventi · Stage=Fase · Milestone=Tappa · Tier=Grado (scelta, MI1: Livello) · Slot=Slot · Loadout=Configurazione · Difficulty=Difficoltà · Trigger=Attivatore · Event=Evento · Element=Elemento · Fishing Spot=Zona di pesca · Bonfire=Falò · Bury=Sotterra · Tracking=Tracciamento · Trapping=Posa di trappole · Surveying=Ricognizione · Trap=Trappola · Rare Species=Specie rara · Fortune=Fortuna · Power Rating=Grado di potenza · Protection Rating=Grado di protezione · Light=Luce · Slayer Master=Maestro sterminatore · Demo=Demo
Abbreviazioni: K/M/B/T = K/Mln/Mld/Bln; XP/hr = PE/h; «Quest - X» = «Missione: X»; «Act 2 - X» = «Atto 2: X». GP con numero: «{0} pezzi d'oro» (MI1 non usa abbreviazioni; solo dove manca spazio «PO»).

## Oggetti e materiali (vincolante)
Ore=Minerale · Bar=Barra · Logs=Tronchi · Coal=Carbone · Charcoal=Carbonella (scelta, MI1: Carbone) · Bones=Ossa · Food=Cibo · Fish=Pesce · Seed=Semi · Herb=Foglia · Potion=Pozione · Rune=Runa · Rune Essence=Essenza runica · Arrows=Frecce · Bolts=Dardi · Boomerangs=Boomerang · Bait=Esca · Compost=Concime · Bird Nest=Nido di uccelli · Sword=Spada · Dagger=Pugnale · Axe=Ascia · Battleaxe=Ascia da guerra · Pickaxe=Piccone · Fishing Rod=Canna da pesca · Bow=Arco · Crossbow=Balestra · Staff=Bastone · Wand=Bacchetta · Shield=Scudo · Helmet=Elmo · Armour=Armatura · Scimitar=Scimitarra · Platebody=Corazza · Platelegs=Gambali · 2H Sword=Spada a 2 mani · Greatsword=Spadone · Javelin=Giavellotto · Spear=Lancia · Arrowtips=Punte di freccia · Arrow Shaft=Aste per frecce · Battlestaff=Bastone da guerra · Vambraces=Avambracci · Cowl=Copricapo · Chaps=Cosciali · Cape=Mantello · Cloak=Mantella (scelta, MI1: Mantello) · Leather=Cuoio · Mallet=Mazzuolo · Anvil=Incudine · Telescope=Telescopio · Snare=Laccio
Bronze=di bronzo · Iron=di ferro · Steel=d'acciaio · Mithril=di mithril · Adamant=di adamantio · Rune (materiale)=runico · Dragon=del drago · Copper=di rame · Stone=di pietra · Normal=normale · Oak=di quercia · Willow=di salice · Maple=di acero · Yew=di tasso · Redwood=di sequoia · Teak=di teak · Mahogany=di mogano
Regole dei nomi (come MI1): sostantivo + «di» + materiale («Spada di bronzo», «Barra d'acciaio», «Elmo di adamantio», «Tronchi di quercia», «Minerale di ferro»). Rune come aggettivo accordato («Spada runica», «Elmo runico»). Dragon: «del drago» («Spada del drago»). Due mani alla fine: «Spada di bronzo a 2 mani». Pozioni: «Pozione + del/della + abilità in minuscolo» («Pozione dell'erbalismo», «Pozione della pesca»), il livello resta («Pozione della pesca I»). Rune: «Runa + dell'/della + elemento» («Runa dell'aria»). Pesce crudo: aggettivo accordato («Trota cruda», «Gamberetto crudo»). Semi: «Semi di + pianta» («Semi di patata»). Erbe: «Foglia di + nome» («Foglia di mantalyme»).

### Incoerenze di MI1 (decise qui)
- Bar: «Barra» in tutti i 34 nomi di oggetti di MI1, «Lingotto» una sola volta (testo generico «Bar»). Si usa sempre **Barra**.
- Task: MI1 usa «Missione» (anche «Missione sterminatore»); in MI2 esistono anche le quest. Quest=Missione, Task=Incarico.
- Tier: MI1 usa «Livello», uguale a Level. Qui Tier=Grado.
- Stack (effetti): MI1 usa «livello» o «accumulo». Qui sempre «accumulo/accumuli».
- Charcoal: MI1 «Carbone», uguale a Coal. Qui Charcoal=Carbonella.
- Cape/Cloak: MI1 «Mantello» per entrambi. Qui Cloak=Mantella.
- Aurora: MI1 «Aura» per gli incantesimi Aurora; qui Aurora (fenomeno di MI2)=Aurora polare.

## Nomi unificati (da completare dopo ogni turno)
