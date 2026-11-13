# NARRATIVE BIBLE (CANON)
## Next-Generation ARPG Framework

> **Authority:** This is the **canon source for all narrative** — premise, history,
> cosmology, geography, factions, characters, and the per-area story beats. Produced by
> the workflow in `20_Story_and_Lore_Plan.md` (Wave 1 ✅). Precedence for *story*:
> **`21` wins** over any other document's narrative wording; `00` still wins for
> parameters and decisions; in-game text (codex, flavor) must match this file.
> **Canon change process:** edit this file + record in `00` §6 version history.
> DLC may only **append** (new regions/threads/entries) — never rewrite what is here
> (`20` §2.2, D-G05). All proper nouns are working names behind `Loc.Key()` (`17` §10).

---

## TABLE OF CONTENTS

1. [Canon Rules](#1-canon-rules)
2. [Cosmology](#2-cosmology)
3. [History & Calendar](#3-history--calendar)
4. [Geography — The Open World](#4-geography--the-open-world)
5. [Factions](#5-factions)
6. [Principal Characters](#6-principal-characters)
7. [The Three Acts — Detailed Beats](#7-the-three-acts--detailed-beats)
8. [Codex Drafts (Wave 0 Content)](#8-codex-drafts-wave-0-content)
9. [Narrative Threads & DLC Hook Map](#9-narrative-threads--dlc-hook-map)
10. [DLC Expansion Playbook](#10-dlc-expansion-playbook)
11. [Lexicon & Naming Conventions](#11-lexicon--naming-conventions)
12. [Acceptance & Validation](#12-acceptance--validation)

---

## 1. CANON RULES

| # | Rule |
|---|------|
| C1 | **One canon.** Any narrative statement that contradicts `21` is wrong, regardless of which document says it (except `00` parameters, which narrative must never contradict). |
| C2 | **DLC is additive.** New drops may add regions, characters, factions, and threads; they may not retcon eras, kill/undeclare Core facts, or edit Core `LRE001–199` entries (`20` §4.2). |
| C3 | **Systems precede promises.** Lore never advertises a mechanic the game lacks (no flasks, no dodge roll, no gold in the slice — `00` §5 backlog). |
| C4 | **Six damage types are canonical** (D-N03). Lore may *explore* the planes behind them (§2) but a DLC may never add a seventh damage type. |
| C5 | **Working names are data.** Every proper noun is rename-safe: it lives behind `Loc.Key()`, and the glossary (§11) is updated in the same change. |
| C6 | **Threads must be owned.** Every open thread (§9) names the drop that resolves it — no dangling mysteries past two releases. |

---

## 2. COSMOLOGY

### 2.1 The structure of reality

```
        the Silent Pantheon (reserved layer — §2.4)
                    ▲
   ┌────────────────┴─────────────────────────────┐
   │  BEYOND THE VEIL — the planes (§2.2)         │
   │  Emberwake · the Still · the Roar            │
   │  the Blight · the Deep                       │
   └────────────────┬─────────────────────────────┘
                    │  THE VEIL  — barrier, torn at AF 0
   ┌────────────────┴─────────────────────────────┐
   │  THE NEAR WORLD (material plane)             │
   │  continents · the Ashen Reach (Core region)  │
   │  the crossing → the Far Shore (reserved)     │
   └──────────────────────────────────────────────┘
```

### 2.2 The planes ↔ damage types

Each damage type has a home plane. This mapping is **canonical flavor** — the mechanics
(limits, caps, conversion) remain `00`/`11`'s domain.

| Plane | Name | Damage type | Nature |
|-------|------|-------------|--------|
| Fire | **the Emberwake** | Fire | Raw, creative-destructive fire; what the shard is a piece of |
| Cold | **the Still** | Cold | Perfect stillness, preservation, the absence of motion |
| Lightning | **the Roar** | Lightning | Motion without matter, voice without body |
| Decay | **the Blight** | Acid | Living corruption — rot that wants to spread |
| Unmaking | **the Deep** | Chaos | Entropy with intent; what thins the Veil from below |
| Material | the Near World | Physical | Everything that can be held, broken, or buried |

### 2.3 The Veil and the breaches

- The Veil kept the planes *near* but not *touching*. It was thinnest over the Reach —
  which is why the Argent Synod's ritual was attempted there.
- **AF 0:** the ritual didn't just tear the Veil over the impact site — it **fractured
  it worldwide**. Each fracture is a **breach**: a place where a plane bleeds into the
  Near World.
- **Open-universe hook:** breaches are the universal DLC carrier. *Any* new region can
  be framed as "another breach" — different plane flavor, same cosmological logic, zero
  new systems (§10).
- The **Warlord's shard** is a fist-sized fragment of the Emberwake, sealed in mortal
  flesh. It is what makes the Keep resonate with every other breach (§7 endgame).

### 2.4 Reserved cosmological layers (DLC-ready, not yet in play)

| Layer | Status | Seed in Core |
|-------|--------|--------------|
| **The Far Shore** (afterlife) | reserved | The fall's dead never "crossed" → that is why they rise as Thralls (`8` M01) |
| **The Silent Pantheon** | reserved | Three old gods, unheard since the Fall: **Vael the Warder** (oaths), **Mourn** (the crossing), **the Emberbright** (fire). The Choir worships fire *because* no god answers — a "gods return" DLC fills this slot |
| Other continents | reserved | The Synod's motherhouse is said to lie "across the water" (§9 T3) |
| A plane's deeper layer | reserved | e.g. descending further into the Undercrypt approaches the Deep (DLC1 carrier, §10) |

> A reserved layer may be *referenced* by Core flavor (as above) but its rules, names,
> and content belong to the drop that activates it.

### 2.5 Why skills exist — fallglass & invocation

**Before the Fall,** touching the planes was the privilege of a few: the Argent Synod
trained for decades to part the Veil by ritual, and ordinary people could do nothing
but pray to gods who had gone silent (§2.4). Power was bloodline, school, or nothing.

**AF 0 changed the medium, not the rules.** When the Veil tore, three things happened
at once:

1. The Fall's heat fused the Reach's soil into glass across the impact flats.
2. Through the fresh fractures, each plane began to bleed into the Near World.
3. The cooling glass **drank** that bleed — and kept it.

The result is **fallglass**: ordinary ash-glass that holds the pressure of the plane it
soaked up as it set. Every piece remembers *one* plane — which is why the six damage
types (rule C4) are also the six grammars of power: Fire from the Emberwake, Cold from
the Still, Lightning from the Roar, Acid from the Blight, Chaos from the Deep (§2.2).

**An active skill gem (`SKL###`, `07` §2.1) is a fallglass shard.** Held, worked, or
spoken over, the shard presses its pattern into the wielder — that transfer is what
fills `KnownSkills` (`04`): the shard teaches the hand. What it teaches depends on the
plane it drank: a shard pulled from a lightning-struck ridge sings differently from one
fished out of a drowned crypt.

**A support gem (`SUP###`) is a lens.** Lenses form where the tear *folded* the glass
instead of snapping it clean — they hold no pattern of their own, only a **bend**.
Bound to a shard (the parent/child link of `07` §2.2), a lens bends how the pattern
flows: wider, faster, harder, colder. That is also why a lens only fits grammars it can
bend without shattering — the **tag compatibility rules** (`07` §3.2) are the physics of
fallglass, not an arbitrary game rule.

**Why anyone can do it (classless, D-I03):** the Fall left no schools and no masters —
only material. A mind strong enough to hold a pattern (the attribute requirements of
`01` §5.1) can invoke it; the body pays in **Mana**, and a cooldown is simply the
pattern cooling in the flesh. There is no bloodline to inherit and no class to join:
**the Fall democratized power by scattering it on the ground.**

**Why gems are loot:** everything that walked through the Fall carries glass in it.
The hollowed still hold fused ash in their empty shapes (M01); the Choir harvests
**embers** — fallglass still molten, gathered warm before it sets clear (the
ember-tithe, §11.1); the Wardens salvage what the army marched over. Killing for shards
is not a game abstraction — it is how the Reach makes a living now.

**Open-universe hook:** fallglass only forms where a plane bleeds through. Every new
breach (§2.3) makes glass flavored by *its* plane — so a new region can introduce new
active and support gems as **data only** (`05`/`07` schemas), with zero code and zero
new systems. Six planes, six damage types, one material: canon can grow forever without
breaking rule C4.

> **Non-promises (rule C3):** lore may never mention item sockets, gems set into
> equipment, or a seventh plane — the current systems carry gems on the character and
> link supports to the shard directly (`04`, `07` §2.2). Adding item sockets would be a
> `00` decision first, a story second.

---

## 3. HISTORY & CALENDAR

### 3.1 Calendar

- **AF — After Fall.** AF 0 = the Sundering (one night). The present is **AF 19**.
- Time before the Fall is referred to informally as "before the Fall"; the Old Kingdom
  is dated "centuries before" — its exact chronology is a deliberate gap (§3.2 G2).

### 3.2 Eras (with deliberate gaps for expansion)

| Era | Span | What happened | Gap left on purpose |
|-----|------|---------------|---------------------|
| **The Veil Age** | ancient | Civilization under an intact Veil; the old faiths; the planes felt but unseen | G1: relics/ruins of pre-Fall works — any DLC may claim them |
| **The Old Kingdom** | centuries before | Built the Sunken Crypt, the Pass, and the Keep; ended in a fall whose cause is unrecorded | G2: *why* the kingdom fell — reserved for a "king's tomb" arc |
| **The Argent Synod** | decades before the Fall | An order of mages studying how to *tap* the Veil for a world-ending ward; built its motherhouse off-continent | G3: the motherhouse and the Synod's true patron — DLC3 payoff (§9 T3) |
| **The Fall** | AF 0, one night | The ritual fails; fire and chaos rain down; the Veil fractures worldwide; evacuation begins; the Warlord holds the pass | — (this is the hinge of all canon) |
| **The Aftermath** | AF 1 – AF 10 | The Thralls rise; the Ashen Choir forms (AF 2) from Synod survivors; the Warlord never leaves the Keep; the Wardens scatter north; the Near World counts its dead | G4: what happened inside the Keep during these years — told in fragments |
| **The Settling** | AF 11 – AF 19 | Survivors regroup behind walls; the Choir grows; the Reach goes quiet. **AF 19: the player arrives** | — (present day) |

---

## 4. GEOGRAPHY — THE OPEN WORLD

> **Open universe ≠ open world.** Areas stay authored rooms/corridors with procedural
> spawns (`16` §2.2); what is "open" is the *canvas*: unclaimed regions, planes, and
> eras that DLC fills with data only.

### 4.1 Region registry (narrative view of the id blocks in `20` §2.3)

| Region | Owner | Area slots | Status | Narrative anchor |
|--------|-------|-----------|--------|------------------|
| **The Ashen Reach** (Core continent) | Core | AR01–AR08 campaign, AR09–AR30 endgame, AR31–44 reserve | **In play** | The Fall's ground zero; slice = AR01–AR03 |
| ↳ Hearthfall | Core | AR04 | post-slice | Hub settlement — the only lit windows left in the Reach |
| ↳ The Glass March | Core | AR05 | post-slice | Deeper fused flats; Act 1 expansion |
| ↳ Cinderwatch | Core | AR06 | post-slice | Choir fortress; Act 1 climax |
| ↳ The Drowned Ossuary | Core | AR07 | post-slice | Crypt depths; Act 2 expansion |
| ↳ The Pass of Spears | Core | AR08 | post-slice | Approach to the Keep; Act 3 expansion |
| ↳ **Resonance Sites** | Core | AR09–AR30 (≥ 10+ per `01` §9.3) | post-slice | Endgame maps — other breaches the Keep's shard echoes with (§7 endgame) |
| **The Undercrypt** | DLC 1 | AR45–AR59 | reserved | The crypt network goes *down* — toward the Deep (slate: *Ashes Below*, `20` §5.3) |
| **The Greymarch** | DLC 2 | AR60–AR74 | reserved | Northern marches; the Wardens' surviving hold (slate: *The Wardens' Return*) |
| **The Ember Coast** | DLC 3 | AR75–AR89 | reserved | Across the water: the Choir's heartland and the Synod's motherhouse (slate: *The Ember Gospel*) |
| **Unclaimed** | future | AR90–AR99 + pattern reserve | reserved | Other continents, the Far Shore, a plane's interior — first claim wins, per §10 |

### 4.2 Travel model (no engine change required)

- **Slice:** linear area exits (`16` §6) — AR01 → AR02 → AR03.
- **Core (post-slice):** **Hearthfall** becomes the hub; exits/waypoints to acts and
  resonance sites are area data (`MapData.exits`, `18` §3.6).
- **DLC:** a new region attaches as new exits from an existing hub/region — data only.
  The player's *route* grows; the *system* never changes.

---

## 5. FACTIONS

### 5.1 Ashen Choir (in play — antagonist of Act 1)

| Aspect | Detail |
|--------|--------|
| Nature | Cult formed AF 2 from Argent Synod survivors and their converts |
| Belief | The Sundering was a **baptism** the world refused; the fire must be completed |
| Structure | **High Cantor** → Choir-magisters → **Cinder Acolytes** (fire mages) → the Rapt (converts) |
| Goal | Harvest embers, gather at Cinderwatch (AR06), trigger a second, total baptism |
| Hook | Internal schism: **moderates** who merely tend the ash vs **radicals** who want to re-tear the Veil — the schism is DLC3's lever |
| Relations | Fights the player on sight; uses Thralls as an involuntary "congregation" |

### 5.2 Wardens (in play — implicit ally)

| Aspect | Detail |
|--------|--------|
| Nature | Remnants of the army that held the pass with the Warlord |
| Structure | Cell-based watch posts; the northern hold (Greymarch) is the last muster |
| Asset | **The only complete written account of the night the shard was bound** — the player's key to understanding Act 3 |
| Hook | They want the shard destroyed; looting/keeping the Keep's relics puts the player at odds with them (DLC2 tension) |
| Relations | Do not contest the player for the Keep; ask what was found there and dislike the answer |

### 5.3 The Bound (in play — Act 3 obstacle)

Not a people but a **pattern**: the Warlord, his garrison, and the wards moving on
broken orders. No dialogue, no parley — combat only (§6). They are the theme made
literal: *duty past the end of duty*.

### 5.4 Reserved factions (referenced, activated later)

| Faction | Seed in Core | Activated by |
|---------|--------------|--------------|
| **The Argent Synod** (remnant) | Synod name in codex; motherhouse "across the water" | DLC 3 |
| **The Silent Pantheon** | §2.4 gods; no answers anywhere in Core | a future god-arc DLC |
| Refugee / merchant network | Hearthfall exists but has no economy layer yet | the gold/NPC backlog (`00` §5) — **post-slice** |

---

## 6. PRINCIPAL CHARACTERS

> Slice scope check: **no NPC dialogue exists in the slice** (no quest/dialogue system,
> `08` §2.1). These characters appear through **codex, area/boss intros, and enviro­mental
> storytelling**; voiced/quest layers are Core post-slice.

### 6.1 The Warlord (B01) — antagonist of Act 3

| Field | Detail |
|-------|--------|
| Title (in game) | **The Warlord** |
| True name | **Draeven** (revealed only in a Warden fragment — §9 T4) |
| Before the Fall | Commander of the Reach's armies; built the evacuation plan he would later die executing (in vain) |
| The bargain | AF 0: with evacuation unfinished, he let Archmage **Ilvara** bind an Emberwake shard into his chest. He survived, could not be killed, and could not leave |
| Now (AF 19) | Mind kept "somewhere kinder" by the shard; body still defends the pass against an enemy that never arrived. Not evil — **obstructed** |
| Fight = story | Phase 1 soldier → Phase 2 commander (tactics, adds) → Phase 3 taps the shard fully: **Warlord's Might** channel, wards crack → **vulnerable windows** (`15` §7, D-N04) |
| Death = release | Defeating him ends the resonance loop's fiction: the pass is finally held by no one; his gear is his legacy (boss loot, D-N05) |
| Open hook | What happens when the shard leaves his chest? (§9 T1 — never answered in Core) |

### 6.2 Archmage Ilvara (mentioned — dead before AF 0 ends)

The Synod's most gifted; performed the ritual; died binding the shard. She is the only
one who *knew* what the shard would cost — her final orders are the Warden account's
core content. Hook: who (or what) taught her the binding? (§9 T3 → DLC3).

### 6.3 The Player — the wanderer

- Arrives AF 19 drawn by rumor and ruin; **classless, faction-unlocked** (D-I03).
- Deliberately unexplained in Core: no prophecy, no chosen-one — the player is *the one
  person who keeps walking toward the ash instead of away*.
- Carries fallglass like anyone in the Reach (§2.5); where their first shards came from
  is never explained — a reserved hook, like everything else about them.
- Reserved hook (any DLC may use, none must): the player crossed no Veil and carries no
  mark — which is exactly why resonance (and Choir attention) behaves oddly around them.

### 6.4 Supporting cast (post-slice NPC layer)

| Character | Working name | Role |
|-----------|--------------|------|
| High Cantor of the Choir | **Corvin** | Act 1 climax commander; DLC3 antagonist |
| Warden captain | **Ilyen Rook** | Keeper of the shard account; quest-giver post-slice |
| Hearthfall reeve | *TBD* | Hub anchor; introduced with the economy layer |

---

## 7. THE THREE ACTS — DETAILED BEATS

> The slice ships one representative area per act (`16` §1); these beats are written so
> the full Core expands each act **without re-writing anything** (beat → more areas).

### Act 1 — The Beginning (AR01 Ashen Fields, lv 1–10)

| Beat | Beat content |
|------|--------------|
| **Arrival** | The player crests the last safe ridge: glass, ash, a sky that will not clear. Area intro card fires (§8 AR01). |
| **Discovery 1** | Hollow Thralls in the furrows — the first fight teaches the truth: these were people. Bestiary unlocks (M01). |
| **Discovery 2** | A Cinder Acolyte's sermon scrawled on a fused wall — the Choir's doctrine in one paragraph (M02 unlock). |
| **Escalation** | Plague Hound packs dig at the ash — the corruption is *moving* (M03 unlock); first elite (M04 cameo or reskin per spawn table). |
| **Climax (slice)** | Exit south — a sealed stair down into the dark: the Sunken Crypt. |
| **Act 1 exit hook** | The Choir is not defending the Fields — they are **harvesting** them. Where do the embers go? (thread T5) |

### Act 2 — The Challenge (AR02 Sunken Crypt, lv 10–20)

| Beat | Beat content |
|------|--------------|
| **Descent** | Water black with corruption; the old kingdom's bone-house (area intro, §8 AR02). |
| **Discovery 1** | Bone Guard on its rounds — duty mirrored: the dead guard a kingdom that ended centuries ago (M04 unlock). |
| **Discovery 2** | A Warden field camp, abandoned in place — first written fragment of **the night the shard was bound** (introduces Ilvara, the bargain; seeds T4). |
| **Escalation** | Ossuary depths: hound dens, elite Bone Guard; the corruption's source is *below*, not above (seeds DLC1, T2). |
| **Climax (slice)** | Forced route upward — the terrain opens onto the Pass of Spears. |
| **Act 2 exit hook** | The Warden fragment ends mid-sentence: *"—and the Archmage said the shard would hold, but not forever."* (T1) |

### Act 3 — The Endgame (AR03 Warlord's Keep, lv 20+)

| Beat | Beat content |
|------|--------------|
| **Approach** | Storm Sirens over the battlements — the wards are still running (M05 unlock). |
| **The gates** | Area intro (§8 AR03): banners, hum, watch for an enemy that never came. |
| **The garrison** | The Bound fight like soldiers: formations, calls, adjustments — read them as an army still executing orders. |
| **Boss** | **The Warlord**, three phases = three stages of a mind (§6.1). Phase 3: the shard taps, wards crack, vulnerable windows open. |
| **Aftermath** | The pass is held by no one. The Keep's shard — freed of its bearer's anchor — begins to **resonate** with every breach the Fall left in the world. |
| **Endgame unlock** | Resonance = the loop's fiction: entering a **Resonance Site** (AR09+) = following the shard's echo to another wound. Higher tiers = deeper resonance (`16` §5). |

**Endgame canon (one paragraph, all tiers):** *The shard in the Keep remembers every
place the Veil broke. It pulls at them; they pull back. Each Resonance Site is a wound
the world still carries — and until they are closed, the Reach will never stop burning.*

---

## 8. CODEX DRAFTS (WAVE 0 CONTENT)

Draft in-game text — **word budgets per `20` §4.3**; each becomes an `LRE` entry
(schema `20` §4.2) with `bodyKey` through `Loc.Key()`. Ids from the Core block.

### 8.1 Areas (25–50 words)

| ID | Ref | Draft |
|----|-----|-------|
| LRE001 | AR01 | *Where the first fire fell. The soil fused to glass beneath a sky of settling ash, and nothing green has grown since. The hollowed dead still walk the furrows, and the Ashen Choir moves among them unbothered — they call this ground holy.* (42 w) |
| LRE002 | AR02 | *Beneath the fields lies the old kingdom's bone-house, sealed when the Veil broke. Chaos seeped down the way water finds low ground. What rests here did not stay resting — the Bone Guard still walks its ancient rounds through water black with corruption.* (42 w) |
| LRE003 | AR03 | *The fortress that held the pass while the world burned behind it. Its gates have not opened since the evacuation ended. The banners still hang, the wards still hum, and something inside keeps watch for an enemy that never came.* (40 w) |

### 8.2 Monsters (40–80 words)

| ID | Ref | Draft |
|----|-----|-------|
| LRE004 | M01 | *The cheapest victims of the Sundering — fieldhands, soldiers, children who could not run fast enough. The fall hollowed them out, and something without will fills the shape they left behind. They work the ash fields still, endlessly, as if the harvest were real. They do not fight for belief; their hands simply remember the work.* (55 w) |
| LRE005 | M02 | *Not every survivor broke. The mages who led the failed ritual walked out of the crater certain the Veil was meant to shatter — that the fire was a baptism the world had refused. They tend the ash, harvest the embers, and welcome each new convert with flame. They are true believers, and true believers never stop knocking.* (57 w) |
| LRE006 | M03 | *Chaos does not corrupt only the dead. The hounds of the old hunt-kennels drank from the seeping dark and came out wrong — longer-limbed, many-jointed, screaming when they lunge. They travel in packs now, nose-down for the scent of living flesh. Where they dig, the corruption is still spreading.* (48 w) |
| LRE007 | M04 | *The royal guard took its oath in life and never heard the king's release. It walks the crypt's rounds in silence, plate furred with grave-moss, shield locked. It does not hate you. It does not see you at all — you are simply not on the roster of things permitted to pass.* (51 w) |
| LRE008 | M05 | *Bound to the keep's battlements by a command none can recall giving, the sirens circle and keel. Lightning walks their fingers; their scream splits stone. They are the Warlord's wards made manifest — proof that the banners still fly, and that the wind has been told to stay.* (47 w) |

### 8.3 Boss (25–50 words)

| ID | Ref | Draft |
|----|-----|-------|
| LRE009 | B01 | *He held the pass so the world could run. When the run ended, he was still holding. The shard in his chest keeps his body at its post and his mind somewhere kinder. He does not want to kill you. He needs you to stop reaching for his gates.* (49 w) |

### 8.4 Factions (40–80 words)

| ID | Ref | Draft |
|----|-----|-------|
| LRE010 | Ashen Choir | *Born from the order that broke the Veil, the Choir does not mourn the Sundering — it celebrates it. Under the High Cantor, its ranks sing the ash down and harvest embers for a baptism they believe is still to come. Every convert is a volunteer; every village they reach is one more congregation. They are not mindless: they remember the world before, and they have decided it was wrong.* (69 w) |
| LRE011 | Wardens | *The army that held the pass with the Warlord, scattered when the evacuation ended. What remains keeps the watch from the northern marches: rosters, maps, and the only complete account of the night the shard was bound. They will not fight you for the keep — but they will ask what you found there, and they will not like the answer.* (60 w) |
| LRE012 | The Bound | *Not a people but a pattern: the Warlord, his garrison, and the wards that outlived them, all moving to the same broken orders. They do not eat, do not parley, do not rest. Something in the shard keeps them at their posts and calls it loyalty. When one falls, the others adjust the line — the defense of the pass continues, against nothing, forever.* (63 w) |

> **Wave 0 scope:** these 13 entries (+ 6 Unique flavor texts, drafted with items in
> `14`) prove the pipeline end-to-end inside the slice (`20` §7 W0).

### 8.5 Lore fragment — why skills exist (LRE013)

| ID | Ref | Draft |
|----|-----|-------|
| LRE013 | fallglass (§2.5) | *When the Veil broke, its heat fused the Reach into glass — and the glass drank the planes as it cooled. Hold a shard to the light and the pattern it drank presses into your palm: that is an invocation. Fold a lens across it, and the pattern bends. No school teaches this. The Fall left no masters, only material. The Choir calls it scripture. The Wardens call it salvage. You have not decided.* (73 w) |

---

## 9. NARRATIVE THREADS & DLC HOOK MAP

Every open thread has a **seed location** and an **owning drop** (rule C6).

| # | Thread | Seeded in (Core) | Resolves in | Status |
|---|--------|------------------|-------------|--------|
| T1 | The shard "would hold, but not forever" — what happens when it leaves the Warlord's chest? | Act 2 fragment + boss death | **deliberately open after Core** — first DLC may claim | open, owned |
| T2 | The corruption goes *down* — what is at the bottom of the Drowned Ossuary? | Act 2 escalation | **DLC 1 — Ashes Below** (the Undercrypt, AR45–59) | reserved |
| T3 | The Argent Synod's motherhouse "across the water" — and who taught Ilvara the binding? | Codex/name-drops; Warden account | **DLC 3 — The Ember Gospel** (the Ember Coast, AR75–89) | reserved |
| T4 | Draeven's true name and the full Warden account of AF 0 | Act 2 Warden camp fragment | **DLC 2 — The Wardens' Return** (the Greymarch, AR60–74) | reserved |
| T5 | Where do the Choir's harvested embers go? | Act 1 exit hook; Cinderwatch (AR06) | **DLC 3** (ember stockpile = the second baptism's fuel) | reserved |
| T6 | The Silent Pantheon — why did the gods stop answering? | §2.4 references only | future god-arc DLC (unassigned) | reserved |
| T7 | The Far Shore — why didn't the fall's dead cross? | M01 bestiary implication | future afterlife DLC (unassigned) | reserved |
| T8 | The Old Kingdom's fall — what ended it before the Fall? | AR02 history silence (gap G2) | future "king's tomb" arc (unassigned) | reserved |
| T9 | Resonance Sites: are the breaches *healing* or *widening*? | Endgame framing (§7) | Core endgame text; may be claimed by any DLC | open, owned |
| T10 | Who first learned to read a shard's pattern — and what did the Argent Synod find when they did? | fallglass canon (§2.5); Synod name-drops | **DLC 3 — The Ember Gospel** (the motherhouse is where fallglass was first worked) | reserved |

---

## 10. DLC EXPANSION PLAYBOOK

### 10.1 Adding a region (the standard move)

1. **Claim a slot** from the registry (§4.1) / id blocks (`20` §2.3) — never reuse.
2. **Write the bible addendum** as a new chapter in `21` (append-only, rule C2):
   region sheet, era placement, factions/characters introduced, threads consumed/added.
3. **Frame it as a breach** (§2.3) or another reserved layer (§2.4) — the cosmology
   already carries it; no new systems.
4. **Author content** in the `18` pipeline: areas, monsters, bosses, Uniques, lore
   entries, achievements (anatomy in `20` §5.1).
5. **Consume at least one Core thread** from §9 or add a new one with an owner —
   no threadless drops (rule C6).
6. **Run the gates** (`20` §6.4): canon review → lint (budgets, ids, Loc.Key, trademark
   grep) → balance (`19` §8 vs ASSASSIN-B/ARCANIST-B) → sign-off in `00` §6.

### 10.2 What a DLC may and may not touch

| May | May not |
|-----|---------|
| Add regions, characters, factions, eras (append) | Rewrite/retcon any section of `21` |
| Add threads; resolve owned threads | Resolve a thread owned by a later drop |
| Explore existing planes / reserved layers | Add a damage type (rule C4) or any `00` decision |
| Add endgame resonance sites | Change combat formulas, schemas, or save format |
| Reference Silent Pantheon / Far Shore (seed) | Activate them without owning the thread (T6/T7) |

### 10.3 Slate (from `20` §5.3, with story hooks attached)

| Drop | Region | Threads | Story pitch (1 paragraph) |
|------|--------|---------|---------------------------|
| Core | the Ashen Reach | seeds T1–T5, T9 | The three acts of §7. |
| **DLC 1 — Ashes Below** | the Undercrypt (AR45–59) | consumes **T2**, claims **T1** | The Ossuary's lowest halls were sealed *before* the kingdom fell — and the water draining down them is going somewhere that answers. Follow the corruption to its mouth; learn what the shard was cut from. |
| **DLC 2 — The Wardens' Return** | the Greymarch (AR60–74) | consumes **T4** | Captain Rook finally has the rest of the account — and a use for it. The Wardens march south to end the shard's hold; the player must decide which side of the pass to stand on. |
| **DLC 3 — The Ember Gospel** | the Ember Coast (AR75–89) | consumes **T3**, **T5** | Across the water, the Choir's heartland is finishing its baptism — and the Synod's motherhouse holds the last page of Ilvara's notes. Burn the gospel before it is read aloud. |

---

## 11. LEXICON & NAMING CONVENTIONS

### 11.1 Glossary seed (every term defined here first — rule C5)

| Term | Definition (canonical) |
|------|------------------------|
| **The Sundering** | The AF 0 ritual failure that shattered the Veil and rained fire/chaos on the Reach |
| **the Fall** | Synonym for the Sundering used in prose; "AF" dates from it |
| **the Veil** | Barrier between the Near World and the planes |
| **breach** | A fracture of the Veil where a plane bleeds through; the universal DLC carrier |
| **resonance / Resonance Site** | The Keep's shard echoing with a breach; the endgame loop's fiction |
| **the shard** | Emberwake fragment bound in the Warlord's chest (AF 0) — *not* a fallglass shard |
| **hollowed / Thrall** | A body emptied by the Fall's residue and animated without will |
| **ember-tithe** | The Choir's harvest of Fallout embers for the second baptism |
| **the crossing** | Passing to the Far Shore; the fall's dead never completed it |
| **the Bound** | The Warlord's garrison-pattern moving on broken orders |
| **fallglass** | Ash fused by the Fall that trapped a plane's bleed as it cooled — the substance of skill (`SKL`) and support (`SUP`) gems (§2.5) |
| **ember** | fallglass still molten, gathered before it sets clear — the object of the Choir's ember-tithe |
| **invocation** | the pattern a fallglass shard presses into its wielder; what systems call a "skill" (§2.5) |
| **lens** | a support gem: fallglass folded at the tear — bends a shard's flow, adds no pattern of its own |
| **AF** | After Fall — the calendar; present is AF 19 |

### 11.2 Naming grammar

| Kind | Pattern | Examples |
|------|---------|----------|
| Places | two-word evocative English, concrete noun + quality | Ashen Fields, Sunken Crypt, Warlord's Keep, Glass March |
| People | short, hard-edged, Germanic/Norse-leaning | Draeven, Ilvara, Corvin, Ilyen Rook |
| Monsters | role-descriptive (what they *do*) | Hollow Thrall, Bone Guard, Storm Siren, Plague Hound |
| Choir vocabulary | liturgical | baptism, cantor, choir, hymn, rapt, gospel |
| Wardens vocabulary | military-record | watch, march, roster, account, muster |
| Planes | one- or two-word, abstract | the Emberwake, the Still, the Roar, the Blight, the Deep |

**Rules:** invented terms appear in §11.1 *before* any text uses them; no proper nouns
from Path of Exile / Grim Dawn / Last Epoch anywhere (checked by CI grep, `20` §6.3);
one glossary update per rename (rule C5).

---

## 12. ACCEPTANCE & VALIDATION

### 12.1 Bible-level acceptance

| ID | Criterion |
|----|-----------|
| B1 | Every invented term appears in §11.1 before use (lint: glossary coverage) |
| B2 | Every region in §4.1 maps to an owner block in `20` §2.3 — no orphan slots |
| B3 | Every thread in §9 has a seed location **and** an owning drop (rule C6) |
| B4 | All §8 drafts within word budgets and behind `Loc.Key()` (`20` §8 N2/N3) |
| B5 | Zero contradictions with `00` parameters, `15` roster, `16` areas (id cross-check) |
| B6 | A DLC addendum never edits prior chapters (append-only review, `20` §5.2) |

### 12.2 Test cases (extends `20` §9)

| # | Case | Expected |
|---|------|----------|
| T-CANON1 | DLC content redefines `LRE001` (Core) | rejected — canon protection (`20` §4.2) |
| T-CANON2 | Text uses a term missing from §11.1 | glossary lint fails CI |
| T-CANON3 | Lore entry references area `AR50` in a Core-only build | cross-ref resolves only when DLC1 active; save loads without it (`13` §4.3) |
| T-CANON4 | Draft exceeds its §8 word budget | lint failure with `bodyKey` pointer |
| T-CANON5 | Any §9 thread with empty "Resolves in" | lint failure (rule C6) |

---

*Document maintained by development team. Created: 2026-11-13. Wave 1 deliverable of
`20_Story_and_Lore_Plan.md`; implements D-G05. Canon changes require an entry in
`00_Index_and_Decision_Log.md` §6. In-game text drafts: §8 (Wave 0).*
