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
8. [Codex Drafts (Wave 0 + W2 Content)](#8-codex-drafts-wave-0--w2-content)
9. [Narrative Threads & DLC Hook Map](#9-narrative-threads--dlc-hook-map)
10. [DLC Expansion Playbook](#10-dlc-expansion-playbook)
11. [Lexicon & Naming Conventions](#11-lexicon--naming-conventions)
12. [Acceptance & Validation](#12-acceptance--validation)
13. [Depth Toolkit — Voices, Motifs & Rules](#13-depth-toolkit--voices-motifs--rules)
14. [Act Boss Story Specs (B01–B03)](#14-act-boss-story-specs-b01b03)

---

## 1. CANON RULES

| # | Rule |
|---|------|
| C1 | **One canon.** Any narrative statement that contradicts `21` is wrong, regardless of which document says it (except `00` parameters, which narrative must never contradict). |
| C2 | **DLC is additive.** New drops may add regions, characters, factions, and threads; they may not retcon eras, kill/undeclare Core facts, or edit Core `LRE001–199` entries (`20` §4.2). |
| C3 | **Systems precede promises.** Lore never advertises a mechanic the game lacks (finite charge/cooldown flasks are active in the online runtime per `00` §6 v1.12; no dodge roll and no gold in the slice — `00` §5 backlog). |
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

### 3.3 The Fall, hour by hour (AF 0)

The single night every account in §3.4 is *about*. Hours are "bell-hours" (the Old
Kingdom's watch system, still scratched on the Keep's walls).

| Bell-hour | Event | Where it echoes in-game |
|-----------|-------|--------------------------|
| **Sundown** | Ilvara begins the working: tap the Veil to power the age-ending ward (§3.2). **Corvin, then a Synod novice, holds the circle's outer lamp** | Choir origin (§5.1, LRE005); Corvin's private truth (§6.5) |
| **Midnight** | The ward inverts — the Veil does not close, it **tears**, worldwide. Fire falls on the ridge above the working; the blast fuses the Fields to glass | AR01 area intro (LRE001); fallglass exists (§2.5) |
| **First hour after** | Through the fresh fractures the planes bleed: chaos seeps down into the Old Kingdom's bone-house; the kennel-hounds drink and come out wrong | AR02 (LRE002), M03 (LRE006) |
| **The night of running** | Evacuation south; hollowed dead rise in the furrows behind the column — those who could not run fast enough | M01 (LRE004); Act 1 beats (§7) |
| **Dawn** | At the pass, the dying Ilvara binds an Emberwake shard into Draeven so he can stand long enough to hold the gate — then dies before finishing her account | B01 (§6.1); the Warden fragment ends mid-sentence (§7, T1/T4) |
| **Days after** | The Keep's gates never open again; AF 2, the circle's survivors conclude the tear was a baptism and form the Ashen Choir | §5.1; M02 (LRE005) |

### 3.4 Contested accounts (the first depth layer)

Four tellings of §3.3 exist in the world. **No account is total fiction and none is
complete** — that is the design. Core never tells the player which is true; the
contradictions resolve only through the threads that own them (§9, rule C6).

| Account | Told by | Gets right | Gets wrong / omits | Seed in Core | Resolves in |
|---------|---------|------------|---------------------|--------------|-------------|
| **The Hymn of the Second Baptism** | Ashen Choir | The Veil *was* already failing; the bleed was killing the land; the ritual began as a ward | Calls the tear an answer, erases the evacuation dead, claims Ilvara "sang the fire down willingly" — she died binding it, singing nothing | Cinderwatch sermons, M02 flavor | **DLC 3** (motherhouse notes, T3/T5) |
| **The Rook Account** | Wardens | Hour-by-hour accuracy; the bargain; the true names (Draeven, Ilvara) | Omits that the pass gate was shut early — the minutes that condemn the order are the minutes the pen skips (§6.5) | Act 2 Warden fragment (§7) | **DLC 2** (T4) |
| **Hearthfall telling** | ordinary survivors | The human scale: names, counting songs, who was left outside which door | Blames the Warlord for barring the gate *before* the villages arrived — contradicts the Rook Account on purpose | hub flavor (post-slice, W2) | Core W2 (side-by-side with T4) |
| **Ilvara's marginalia** | the first person herself | *Why* the ritual was attempted — the ward was failing regardless, and the Deep was already thinning the Veil from below | Stops mid-page; the last leaf is missing; her calculated blast radius raises the question no Core text answers: **was the tear accepted?** | name-drops (§6.2) | **DLC 3** (T3) |

> **Depth rule:** a new region or DLC may add a *fifth* telling (append, rule C2) but
> may never delete or "correct" one of these four — the disagreement is the content.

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

### 4.3 Core area narrative sheets (AR04–AR08, post-slice)

Narrative-only: level bands, rosters, spawn budgets and boss stats are authored at W2
in `16` / `15` / `19` — these sheets decide *what each area means*, not its numbers.
Codex drafts: §8.7 (LRE017–021).

| ID | Area | Kind | Act | Narrative purpose | What it reveals | Motif (§13.2) |
|----|------|------|-----|-------------------|-----------------|---------------|
| AR04 | **Hearthfall** | hub | between acts | The only settlement with lit windows; home of the NPC/economy layer (post-slice) and of the *Hearthfall telling* (§3.4) — ordinary survival spoken in counting songs (voice V3) | What life after the Fall actually looks like; the human cost the epic accounts skip (D4) | **Unlit windows** (lit here, by hand) |
| AR05 | **The Glass March** | campaign | Act 1 | Deeper fused flats beyond AR01, walked flat by the blast wave; open-air Choir ember-harvest with warded wagons heading east | **T5:** where the embers go; the Choir as an organized supply line, not just raiders | **Ash that never settles** |
| AR06 | **Cinderwatch** | campaign | Act 1 climax | Choir fortress around the largest ember vent; seat of High Cantor Corvin (§6.4); the Hymn carved into every wall | **T5:** second-baptism logistics; Corvin's doctrine made architectural | **Closed gates** — burned open, inverted |
| AR07 | **The Drowned Ossuary** | campaign | Act 2 | Crypt depths below AR02: black water risen until it met the kings' bone-house | **T2:** the corruption drains *down* (DLC1 carrier); seeds gap G2 without answering it | **Rosters & names** (kings named on the wall, roster ends mid-name) |
| AR08 | **The Pass of Spears** | campaign | Act 3 | The approach: an Old Kingdom army that stopped here and never unloaded — thousands of spears standing where their owners fell | **§6.5 made physical:** the pass gate bears *two closure times scratched into its iron* — the second an hour before the first (Rook's skipped hour) | **Closed gates** + **rosters** |

### 4.4 Resonance sites (AR09–AR30) — endgame fiction framework

Every site is a **breach** (§2.3) the Keep's shard now pulls against (§7 endgame).
Authoring template — each site must supply all four:

1. **Plane flavor** from §2.2 (decides damage flavor of mods/monsters — data only).
2. **A specific wound**: what this place is *physically* (never a generic dungeon).
3. **A lore entry** (`LRE`, word budget 25–50) — template example: LRE022 (§8.8).
4. **A tier ladder** per `16` §5 (monsterLevel = base + (tier−1)×5).

Six seeded sites, one per plane — the pattern every further site follows:

| ID | Site | Plane / damage | The wound |
|----|------|----------------|-----------|
| AR09 | **Ashglass Caldera** | Emberwake / Fire | The ridge's twin — a crater still burning from inside; shadows on its rim lean toward the center |
| AR10 | **Stillmere** | Still / Cold | A lake that froze mid-splash the night the Veil tore; everything in it is still trying to move |
| AR11 | **Roarcliff** | Roar / Lightning | A cliff struck at the same instant worldwide — lightning that never finished grounding |
| AR12 | **Weeping Fen** | Blight / Acid | Where the seep first found open water; the fen digests and forgets |
| AR13 | **Deepmouth** | Deep / Chaos | A sinkhole that exhales; the ground here refuses to be mapped twice |
| AR14 | **The Sundered Mile** | Material / Physical | The old north road folded back on itself by the blast — distance here is measured in wounds |

AR15–AR30 remain unauthored slots: W2 and DLCs claim them from this template
(`20` §2.3 id blocks), each adding its own motif row to §13.2 if it introduces one.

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
| Hearthfall reeve | **Odvar Stenn** | Hub anchor; keeps the lamp schedule and the door count; introduced with the economy layer |

### 6.5 Secrets no one says aloud

Each secret follows rule **D3** (§13.3): it names *how it surfaces* in Core and *who
owns its resolution*. Secrets are never delivered by a narrator — only by fragments,
boss intros, and contradictions between §3.4 accounts.

| Character | Public story | The private truth | How it surfaces in Core | Owner |
|-----------|--------------|-------------------|-------------------------|-------|
| **The Warlord** (§6.1) | Defender who held the pass | The shard does not only keep him standing — it keeps him *choosing* the pass. It speaks to him in **his daughter's voice**; she never left the Fields, and he does not know what she is now | Never stated. Only: he answers a voice you cannot hear (boss intro line), and phase 3 (the shard taps) plays like *relief* to him | **T1** — claimable by the first DLC; Core keeps the ambiguity (D5) |
| **Ilvara** (§6.2) | The archmage whose ritual failed | Her marginalia show she **calculated the tear's radius and accepted it** — murderer or the only honest expert of her age is unresolved | Name-drops + the missing last leaf of her account | **DLC 3** (T3) |
| **Corvin** (§6.4) | Chosen voice of the fire | He was the novice at the outer lamp (§3.3). He did not hear a god that night — he heard **silence**, and decided silence deserved an answer. His faith is grief wearing a liturgy | Never in Core; a sermon that slips into first person for one line, then back | **DLC 3** (T3/T5) |
| **Ilyen Rook** (§6.4) | Keeper of the true account | She **shut the pass gate before the last column of villagers reached it.** Her account is exact in every particular except the hour that indicts her | The Act 2 fragment *skips an hour* no one explains (§7) | **DLC 2** (T4) |
| **The player** (§6.3) | A wanderer who keeps walking toward the ash | *No secret assigned in Core* — deliberately blank | — | any DLC may claim one; none must (D5) |

---

## 7. THE THREE ACTS — DETAILED BEATS

> The slice ships one representative area per act (`16` §1); these beats are written so
> the full Core expands each act **without re-writing anything** (beat → more areas).
> **Mechanical** view (routes, gates, completion, save state): `23` §2.3 — acceptance
> A8 cross-checks that the two orders match.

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
| **Discovery 2** | A Warden field camp, abandoned in place — first written fragment of **the night the shard was bound** (introduces Ilvara, the bargain; seeds T4). The page is exact… except it **skips an hour** no one explains (seeds §6.5) |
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

### 7.4 Full Core act structure (post-slice expansion)

The slice ships one area per act; the full Core runs this order. Levels/rosters are
authored at W2 (`16`, `19`) — this table fixes **narrative order and hand-offs only**.

| Act | Route | What the player learns between fights | Act climax |
|-----|-------|----------------------------------------|------------|
| **1 — The Beginning** | AR01 Ashen Fields → **AR04 Hearthfall** (hub) → AR05 Glass March → AR06 Cinderwatch | The Fall (AR01), then ordinary survival (AR04), then the Choir as an *organization* with wagons and a schedule (AR05) | Cinderwatch: **B02** under Corvin's command (§7.5); Corvin withdraws alive — he is reserved for DLC3 |
| **2 — The Challenge** | AR02 Sunken Crypt → **AR07 Drowned Ossuary** → back through AR04 | The dead's duty (AR02), the skipped hour and the Warden account (AR02 fragment), then the kings and the *downward* drain (AR07) | AR07 depths: **B03**; the corruption's mouth is seen but not entered (hands T2 to DLC1) |
| **3 — The Endgame** | AR08 Pass of Spears → AR03 Warlord's Keep | The spear-field and the gate with two closure times (§6.5 truth, AR08) — the player arrives at the Keep already knowing the account is doctored | **B01 The Warlord** (§6.1); the shard breaks free → endgame unlock (§7) |

Hub rule: **AR04 sits between every act** — the Hearthfall telling (§3.4) plays there
between the acts that contradict it, which is where D4 (scale intimacy) pays off.

### 7.5 Boss arc seeds (Core B02–B06)

Working names (rule C5, rename-safe). **Ids are narrative reservations only** — stats,
phases and AI are authored in `15` / `19` at W2; B01 is fully specified already.
**Full story specs (intros, phases-as-narrative, death states, drops): §14.**

| Id | Sits at | Name (working) | Narrative role | Depth hook |
|----|---------|----------------|----------------|------------|
| B02 | AR06, Act 1 climax | **The Answering Flame** | The Choir's first convert who walked into the crater and came back burning — the living proof of the Hymn; Corvin commands the siege, she *is* the siege | D2: she is not lying — she walked in and the fire let her out (T5) |
| B03 | AR07, Act 2 climax | **The Ossuary King** | Last of the Old Kingdom, seated in the drowned bone-house, still refusing to abdicate — the Warlord's mirror: duty past the end of duty | Seeds gap G2 but never answers it (the *why* stays reserved); D2: his people kept *something* by his staying |
| B04 | AR09 (Fire site), endgame | **The Cinder-Stuck** | An Emberwake native caught in the first tear when the crater fused — it pushes the rim downward trying to pry its way back through the glass | Seeds T9: crater shadows lean inward because the tear is pulling both ways |
| B05 | AR10–AR13 sites, endgame | **The Plane-Bound Chorus** | Plane-keyed breach guardians formed where Still/Roar/Blight/Deep hardened inside Core wounds (*Mid-Splash Warden*, *Unfinished Strike*, *Fen-Maw*, *Breath of the Sink*) | Data-only site variants (`15` §7.6, `16` §1.2) sharing one thematic echo |
| B06 | AR14 (Physical site), endgame | **The Mile-Warden** | An Old Kingdom road-sentry crushed inside the folded mile at AF 0, measuring every intruder against a distance that no longer adds up | Closes Core's `01` §9.3 "5+ bosses" requirement (`B01–B06`); mirrors `AR08` spear rosters |

> **Optional Wing / Side Bosses (`SB01–SB02`, mechanical detail `15` §7.6):** `SB01 Furnace-Speaker Vael` (eastbound Choir wagon pocket in `AR05 Glass March`, reinforces T5 logistics) and `SB02 Kennel-Master Vorn` (kennel dead-end wing in `AR02 Sunken Crypt`, shows the Plague Hound corruption vector).

---

## 8. CODEX DRAFTS (WAVE 0 + W2 CONTENT)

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

> **Wave scope:** LRE001–013 (§8.1–8.5) + the 6 Unique flavor texts (§8.9) are the
> **W0** deliverables — drafted now, proven end-to-end in the slice (`20` §7 W0).
> §8.6–8.8 (depth voices, AR04–08, resonance template) are drafted now but **delivered
> with W2** — they hang on post-slice content.

### 8.5 Lore fragment — why skills exist (LRE013)

| ID | Ref | Draft |
|----|-----|-------|
| LRE013 | fallglass (§2.5) | *When the Veil broke, its heat fused the Reach into glass — and the glass drank the planes as it cooled. Hold a shard to the light and the pattern it drank presses into your palm: that is an invocation. Fold a lens across it, and the pattern bends. No school teaches this. The Fall left no masters, only material. The Choir calls it scripture. The Wardens call it salvage. You have not decided.* (73 w) |

### 8.6 Depth drafts — three voices (LRE014–016, delivered with W2)

One entry per narrative voice of §13.1; they ship in the W2 wave (`20` §7), not W0.

| ID | Voice | Draft |
|----|-------|-------|
| LRE014 | Warden record (ref: Act 2 fragment, T4) | *After-action, third day. Gate shut at the fourth bell. Columns behind the wall: counted. Columns that did not reach it: not counted — that is the whole of the method. Captain's hand does not shake; the pen skips an hour. Rook, keeper of accounts.* (43 w) |
| LRE015 | Choir liturgy (ref: Ashen Choir, T5) | *You were not refused by the sky; you were chosen by it. When the Veil tore, it tore for you — every ash that lands on your tongue is a word you were meant to swallow. Sing, rapt. The second baptism does not begin until the last unbeliever is warm.* (49 w) |
| LRE016 | Hearthfall oral (ref: hub, W2) | *Hearthfall counting song, taught before the doors are barred: Ash on the sill, ash on the stair, one door shut and no one there. Two doors shut and a name I knew, three doors shut — and the singing through. Four doors shut, and the ash is kind, it keeps the faces you left behind. Mothers say the last line is a blessing. The Wardens say it is a warning.* (69 w) |

### 8.7 Core area drafts — AR04–AR08 (LRE017–021, delivered with W2)

Bands: 25–50 words (`20` §4.3). Sheets they belong to: §4.3.

| ID | Ref | Draft |
|----|-----|-------|
| LRE017 | AR04 Hearthfall | *Twice rebuilt from the ash of the first settlement, Hearthfall bars its doors at dusk and feeds its lamps until dawn. Its people count doors, names and days — never what they lost. Travelers call it the last lit window in the Reach. The Hearthfallers simply call it home, and say it as if daring the fire to argue.* (49 w) |
| LRE018 | AR05 Glass March | *Beyond the Fields the blast walked on, fusing ditch and dune into one unbroken sheet. Wind across the ridges makes the march ring like struck glass — the Choir says the land is singing its hymn back. Harvest crews work it openly now, carting embers east behind warded wagons.* (44 w) |
| LRE019 | AR06 Cinderwatch | *The Choir's fortress stands around the largest vent — a wound that has burned without diminishing since the night the sky fell. Here the Hymn is carved into every wall, the wagons are unloaded, and the High Cantor keeps a room empty for the guest he expects: fire itself.* (50 w) |
| LRE020 | AR07 Drowned Ossuary | *Below the crypt the old kingdom kept its kings, and the water came black and patient until the two met. The Bone Guard still presents arms to a throne standing in corruption. Whatever is draining downward has not reached the bottom floor. The rosters on the wall end mid-name.* (50 w) |
| LRE021 | AR08 Pass of Spears | *The old kingdom's last army stopped here and never unloaded. Thousands of spears stand where their owners fell — a crop that failed. Above them the keep's wards hum. The gate still bears two closure times scratched into its iron: the second an hour before the first.* (47 w) |

### 8.8 Resonance-site entry template (LRE022 example, delivered with W2)

Every site in §4.4 gets an entry in this shape (25–50 words):

| ID | Ref | Draft |
|----|-----|-------|
| LRE022 | AR09 Ashglass Caldera | *The ridge's twin: a crater that has burned from inside since the night of the Fall, its floor glassed and its heat argumentative. The shard in the Keep pulls at it; it pulls back. Walk the rim and your shadows lean toward the center. Everything here is trying to be somewhere else.* (41 w) |

### 8.9 Unique flavor texts (W0 — the 6 slice Uniques)

`flavorText` fields on Uniques (`14` §3.4, `17` §7.2 — shown italic on hover).
Base `baseTypeId` assigned at authoring (`05` §5); names follow §11.2. Every flavor
uses ≥ 1 §13.2 motif.

| ID | Name | Base (slot) | Flavor text | Story source | Motif |
|----|------|-------------|-------------|--------------|-------|
| UNI001 | **The Long Vigil** | Shield (OffHand) | *He has not set it down in nineteen years. It still holds a gate that no one is coming to — and it would rather you did.* (26 w) | The Warlord / AR03 | closed gates |
| UNI002 | **Vestment of the Rapt** | Chest (Body) | *Stitched from the rapt's first shroud and washed in ash that will not settle. The Choir says it will be worn once more — and not by the dead.* (28 w) | Ashen Choir / M02 | ash that never settles |
| UNI003 | **Oathbound Greathelm** | Helm (Head) | *The visor still locks. Inside, the plates have grown together where a face used to be — and the roster of the guard continues without him.* (25 w) | Bone Guard / M04 | rosters & names |
| UNI004 | **Hound-Tooth Dirk** | Dagger (MainHand) | *Cut from a fang that kept growing after its owner died in the ash. It still wants to close on something; the wrist it lives on is the compromise.* (29 w) | Plague Hound / M03 | ash that never settles |
| UNI005 | **Siren's Circuit** | Ring (Finger) | *Lifted from a battlement where the air never stopped shouting. It hums before storms, before blades, and once before a word you were about to say.* (26 w) | Storm Siren / M05 | humming wards |
| UNI006 | **Signet of the Unremembered** | Ring (Finger) | *Pried from a hand that kept working after the man stopped. On the finger it fits, small tasks become the only tasks that matter — old orders, worn smooth.* (28 w) | Hollow Thrall / M01 | rosters & names |

---

## 9. NARRATIVE THREADS & DLC HOOK MAP

Every open thread has a **seed location** and an **owning drop** (rule C6).

| # | Thread | Seeded in (Core) | Resolves in | Status |
|---|--------|------------------|-------------|--------|
| T1 | The shard "would hold, but not forever" — what happens when it leaves the Warlord's chest? | Act 2 fragment + boss death | **deliberately open after Core** — first DLC may claim | open, owned |
| T2 | The corruption goes *down* — what is at the bottom of the Drowned Ossuary? | Act 2 escalation; **armed** when B03 falls (§14.3) | **DLC 1 — Ashes Below** (the Undercrypt, AR45–59) | reserved → armed |
| T3 | The Argent Synod's motherhouse "across the water" — and who taught Ilvara the binding? | Codex/name-drops; Warden account | **DLC 3 — The Ember Gospel** (the Ember Coast, AR75–89) | reserved |
| T4 | Draeven's true name and the full Warden account of AF 0 | Act 2 Warden camp fragment | **DLC 2 — The Wardens' Return** (the Greymarch, AR60–74) | reserved |
| T5 | Where do the Choir's harvested embers go? | Act 1 exit hook; Cinderwatch (AR06); route revealed at B02 (§14.2) | **DLC 3** (ember stockpile = the second baptism's fuel) | reserved → route known |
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
| **bell-hour** | The Old Kingdom's watch system, still scratched on the Keep's walls — how AF 0 is timed (§3.3) |
| **the Argent Synod** | The order of mages that tapped the Veil and broke it; its motherhouse lies "across the water" (§3.2, §9 T3) |
| **second baptism** | The Choir's goal: a total fire meant to "finish" what the Sundering started (§5.1) |
| **the Rapt** | The Choir's converts — those who have "answered the fire" |
| **Cantor** | Choir rank: a preacher who leads the hymn; the **High Cantor** leads the order (§5.1) |
| **Vael the Warder** | God of oaths; silent since the Fall (§2.4) |
| **Mourn** | God of the crossing (the passage to the Far Shore); silent since the Fall (§2.4) |
| **the Emberbright** | God of fire; silent since the Fall — what the Choir worships in the dark (§2.4) |
| **the Hymn of the Second Baptism** | The Choir's canonical telling of AF 0 (§3.4) |
| **the Rook Account** | The Wardens' written account of AF 0, kept by Captain Rook (§3.4) |
| **reeve** | The elected head of a settlement; Hearthfall's is Odvar Stenn (§6.4) |

### 11.2 Naming grammar

| Kind | Pattern | Examples |
|------|---------|----------|
| Places | two-word evocative English, concrete noun + quality | Ashen Fields, Sunken Crypt, Warlord's Keep, Glass March |
| People | short, hard-edged, Germanic/Norse-leaning | Draeven, Ilvara, Corvin, Ilyen Rook, Odvar Stenn |
| Uniques (items) | epithet/owner + abstract noun, or "Noun of the X" — 2–4 words, no affix grammar | The Long Vigil, Vestment of the Rapt, Signet of the Unremembered |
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
| B4 | All §8 and §14 drafts within word budgets and behind `Loc.Key()` (`20` §8 N2/N3) |
| B5 | Zero contradictions with `00` parameters, `15` roster, `16` areas (id cross-check) |
| B6 | A DLC addendum never edits prior chapters (append-only review, `20` §5.2) |
| B7 | Every §6.5 secret names a surfacing method and an owner; every §8 draft uses a §13.1 voice and ≥ 1 §13.2 motif where required (T-CANON6/7) |

### 12.2 Test cases (extends `20` §9)

| # | Case | Expected |
|---|------|----------|
| T-CANON1 | DLC content redefines `LRE001` (Core) | rejected — canon protection (`20` §4.2) |
| T-CANON2 | Text uses a term missing from §11.1 | glossary lint fails CI |
| T-CANON3 | Lore entry references area `AR50` in a Core-only build | cross-ref resolves only when DLC1 active; save loads without it (`13` §4.3) |
| T-CANON4 | Draft exceeds its §8 word budget | lint failure with `bodyKey` pointer |
| T-CANON5 | Any §9 thread with empty "Resolves in" | lint failure (rule C6) |
| T-CANON6 | Lore fragment written in a voice missing from §13.1 | lint failure listing the allowed voices |
| T-CANON7 | A §6.5 secret with no "How it surfaces" or no owner | lint failure (rule D3) |

---

## 13. DEPTH TOOLKIT — VOICES, MOTIFS & RULES

> Depth is engineered, not improvised. Everything a writer needs to make a new entry,
> area, or DLC *feel* like the same world lives here. New regions may **append** voices
> and motifs (rule C2); they may never remove one.

### 13.1 Narrative voices (genre registry)

Every piece of written content uses **exactly one** of these voices. Lint checks
membership (T-CANON6). The default codex voice is V0.

| # | Voice | Source in-world | Grammar | Vocabulary | Example use |
|---|-------|-----------------|---------|------------|-------------|
| V0 | **Codex neutral** | the game's bestiary | third person, present ("The ash still falls") | plain, concrete nouns | LRE001–013 bodies |
| V1 | **Choir liturgy** | hymns, sermons | second person, present, urgent ("You were chosen by it") | baptism, rapt, hymn, warm | LRE015; Cinderwatch flavor |
| V2 | **Warden record** | rosters, after-action notes | past, passive, numbers over feelings ("Gate shut at the fourth bell") | watch, muster, account, counted | LRE014; Act 2 fragment |
| V3 | **Hearthfall oral** | counting songs, sayings | simple present, rhythmic, rhyming optional | doors, ash, names | LRE016; hub flavor |
| V4 | **Ilvara's marginalia** | the archmage's notes | first person, present, technical — may cut off mid-sentence | ward, radius, bleed | name-drops; DLC3 leaf |
| V5 | **Boss intro** | the arena card | second person, short, 1–2 sentences, present | you / he / it | B01 intro (§7) |

**Rule:** quoted fragments (kind `LoreFragment`, `Item`) take their source's voice;
narrative summaries always use V0. `20` §6.3 style rule 1 is read with this registry.

### 13.2 Motif registry (recurring images)

Every area, boss, and Unique flavor text uses **≥ 1 motif** from this table — the
cheap way to make 44 Core areas and 3 DLC regions read as one world.

| Motif | Means | Must appear in | Must never appear in |
|-------|-------|----------------|----------------------|
| **Ash that never settles** | grief that will not finish | AR01 areas, Choir text | comfort scenes (Hearthfall warm rooms) |
| **Closed gates** | duty vs. abandonment | AR03, Warden text, Rook's account | Choir sites — they burn their doors open |
| **Rosters & names** | the dead counted | Bone Guard, Bound, Warden fragments | — |
| **Unlit windows** | the world after | Hearthfall, any hub | Cinderwatch (always lit) |
| **Humming wards** | energy without purpose | AR03, Storm Sirens | — |
| **Held breath** | the unsaid | boss intros, area cards | — |

A DLC region appends its own motif row (e.g. *draining water* for the Undercrypt) and
must then use it at least twice.

### 13.3 Depth rules

| # | Rule | Meaning |
|---|------|---------|
| D1 | **Ambiguity over twist** | Contradictions (§3.4) resolve only through §9 threads — Core never delivers a "it was all X" reveal |
| D2 | **Every villain has a true sentence** | An antagonist's belief must be partially correct (the Choir is right that the Veil was failing) |
| D3 | **Secrets need an owner** | Every secret (§6.5) names how it surfaces and who resolves it — extends C6 to sub-surface depth |
| D4 | **Scale intimacy** | Every epic fact (the Fall) needs one human echo: a counting song, a roster line, an unlit window |
| D5 | **Silence is content** | Things left unexplained in Core (player's origin, the Warlord's voice) stay unexplained — depth ≠ answering everything |
| D6 | **No edge-for-edge** | Bleakness comes from loss, duty and loyalty — never from gratuitous cruelty (tone: `01`, Grim Dawn × PoE) |

---

## 14. ACT BOSS STORY SPECS (B01–B03)

> **Scope:** narrative spec only. Skills, HP, telegraphs and phase *mechanics* are
> authored at W2 in `15` / `19`; phase **counts** follow `06B` (campaign bosses 1–2
> phases → B02/B03 get **2**; endgame B01 gets **3**). Each boss ships two strings:
> an `introKey` one-liner (voice **V5**, shown on `BossAggro`, `20` §4.2) and a codex
> body (`bodyKey`, budget 25–50). Codex drafts here are part of acceptance **B4**.

### 14.1 B01 — The Warlord (Act 3 · AR03 · endgame)

| Field | Spec |
|-------|------|
| **What the player knows before aggro** | Everything except the daughter's voice: the Warden fragment named the bargain (§7 Act 2), AR08's gate showed the account was doctored (§7.4), the codex carried the rumors (LRE009) |
| **Intro (V5)** | *"He has held this gate for nineteen years against nothing. You are something. Do not be proud of it."* |
| **Codex** | **LRE009** (§8.3, W0) |

**Phases as narrative (3 — endgame):**

| Phase | Story beat | Mechanical intent (authored in `15`) |
|-------|------------|----------------------------------------|
| P1 — *The soldier* | He fights like garrison duty: stance, guard, no wasted motion. The Bound hold formation around him | standard telegraphs; formation adds |
| P2 — *The commander* | He stops dueling and **commands** — the line reorganizes around his gestures; he never chases | repositioning adds; he holds ground |
| P3 — *The shard answers* | He taps the shard fully. **This is where §6.5 happens:** he is listening to her voice while the wards crack | Warlord's Might channel → wards crack → vulnerable windows (D-N04, `15` §7) |

- **Death & world state:** the pass is held by no one; the shard, freed of its bearer,
  starts resonating with every breach → **endgame unlock** (§7). His gear is his
  legacy (boss loot, D-N05); drop affinity **UNI001 The Long Vigil** (flavor ownership —
  loot table authored in `14`/`16`).
- **Threads:** arms **T1** (what leaves his chest?) and **T9** (resonance). Never
  resurrected in Core; the first DLC may claim T1 (§9).

### 14.2 B02 — The Answering Flame (Act 1 climax · AR06 · campaign)

| Field | Spec |
|-------|------|
| **Identity** | The Choir's first convert who walked into the crater at midnight and came back burning — the living proof of the Hymn. **D2:** she is not lying; the fire did let her out (§6.5 Corvin needs her to be the answer) |
| **Before the fight** | Through AR06 (LRE019): wagons unloading, Hymn carved into every wall, Corvin's empty room. **Corvin commands from the stair, then withdraws with the Hymn while she holds the floor** — he is reserved for DLC3 (§7.4) |
| **What the player knows** | AR05 showed the harvest route; the Hymn's claim that "the fire answers" is standing in front of you |
| **Intro (V5)** | *"She walked into the crater and the fire let her out. It has been waiting for her to come back."* |
| **Codex** | **LRE023** (§14.5, W2) |

**Phases as narrative (2 — campaign):**

| Phase | Story beat | Mechanical intent (authored in `15`) |
|-------|------------|----------------------------------------|
| P1 — *The Cantor* | She conducts the fight like a hymn — gestures, not swings; the vent's heat answers her hands | fire fields on gesture cues; adds as singing acolytes |
| P2 — *The Answer* | She stops holding back: the crater's fire comes up through her. Across the hall, **the empty room Corvin keeps catches fire — the guest has arrived** (ties LRE019) | full-Fire phase; telegraphed bursts per `15` §7 |

- **Death & world state:** she dies mid-hymn — the last line unfinished (**held
  breath** motif); the vent quiets. Most of the stockpile has already shipped east,
  so **T5 survives** intact. Corvin withdraws east with the Hymn → the Choir's center
  of gravity shifts (seeds T3/T5).
- **Threads:** reveals T5's *route* (east, across the water) without resolving it.
  Drop affinity **UNI002 Vestment of the Rapt**.

### 14.3 B03 — The Ossuary King (Act 2 climax · AR07 · campaign)

| Field | Spec |
|-------|------|
| **Identity** | Last of the Old Kingdom, seated in the drowned bone-house for four centuries, refusing to abdicate. **Mirror of the Warlord** (duty past the end of duty) and **D2:** his staying kept the names on the wall dry |
| **Before the fight** | AR07 (LRE020): the throne standing in corruption, guard presenting arms, rosters ending mid-name. He does not rise to receive you |
| **What the player knows** | The skipped hour (§6.5), the corruption draining down (T2), and that this man was *there* when his people ended |
| **Intro (V5)** | *"He will not abdicate. The water rose to his knees and he called it a petition."* |
| **Codex** | **LRE024** (§14.5, W2) |

**Phases as narrative (2 — campaign):**

| Phase | Story beat | Mechanical intent (authored in `15`) |
|-------|------------|----------------------------------------|
| P1 — *The Court* | Seated, unhurried, ceremonial — a nod, and the Bone Guard obeys. He fights as if an audience is expected | guard adds on nod cues; slow, readable telegraphs |
| P2 — *Abdication* | When the fight reaches the **wall of names**, he **stands** for the first time in centuries — not for the crown, for the names. The water answers him | enrage-by-duty; water-level hazard; telegraphed throne swings |

- **Death & world state:** he **sits back down**, and stays. The ward ends — the
  standing water drains through the floor in hours and **the way to the lowest floor
  opens**: T2 is now *armed* (DLC1's door is physically open). The rosters stay on
  the wall (the names survive — D4). His last words go down with the water: the player
  hears *something* about why the kingdom fell and never learns it in Core (**G2 kept,
  D5**).
- **Threads:** arms **T2**; seeds G2 without answering it. Drop affinity **UNI003
  Oathbound Greathelm**.

### 14.4 Boss → thread & drop map

| Boss | Act | Phases | Intro trigger | Threads | Drop affinity | Codex |
|------|-----|--------|---------------|---------|---------------|-------|
| B01 The Warlord | 3 | 3 (endgame) | `BossAggro` | arms T1, T9 | UNI001 | LRE009 (W0) |
| B02 The Answering Flame | 1 | 2 | `BossAggro` | reveals T5 route | UNI002 | LRE023 (W2) |
| B03 The Ossuary King | 2 | 2 | `BossAggro` | arms T2, seeds G2 | UNI003 | LRE024 (W2) |
| B04 The Cinder-Stuck | endgame (`AR09`) | 3 (`15` §7.6) | `BossAggro` | deepens T9 | UNI004 (*Hound-Tooth Dirk*) | LRE025 (W2) |
| B05 The Plane-Bound Chorus | endgame (`AR10–AR13`) | 3 (`15` §7.6) | `BossAggro` | plane-keyed T9 | UNI005 (*Siren's Circuit*) | LRE026 (W2) |
| B06 The Mile-Warden | endgame (`AR14`) | 3 (`15` §7.6) | `BossAggro` | echoes `AR08` rosters | UNI006 (*Signet of the Unremembered*) | LRE027 (W2) |

> **Optional Wing / Side Bosses:** `SB01 Furnace-Speaker Vael` (`AR05`) and `SB02 Kennel-Master Vorn` (`AR02`) use 1-phase `MonsterKilled` codex unlock paths via their faction/beast entries (`LRE005`/`LRE006`).

### 14.5 Boss codex drafts (`LRE023–027`, delivered with W2)

| ID | Ref | Draft |
|----|-----|-------|
| LRE023 | B02 The Answering Flame | *The first to walk into the crater came back burning and has not cooled since. The Choir points at her the way others point at scripture: proof that the fire answers. She does not preach. She repeats — one hymn, forever, in a voice that lights the dark.* (47 w) |
| LRE024 | B03 The Ossuary King | *The last king of a kingdom that ended centuries ago still holds court in black water. He does not rise, does not speak, does not abdicate. His guard presents arms; he accepts. Whatever ended his people, he was there for it — and it is not your business.* (47 w) |
| LRE025 | B04 The Cinder-Stuck | *Something native to the Emberwake came halfway through when the crater fused, and glass closed around its ribs before it could turn back. Every flame it throws is not anger, only trying to melt the rim wide enough to finish leaving.* (41 w) |
| LRE026 | B05 The Plane-Bound Chorus | *Four wounds in the Reach refused to scar clean. Where cold stalled mid-splash, lightning stayed upright, fen-water chewed bone, or stone exhaled, the tear grew a keeper around itself. Each answers a different plane, and each guards the same quiet.* (40 w) |
| LRE027 | B06 The Mile-Warden | *He still measures every pace between milestone zero and milestone one, though the road folded ten leagues into eleven footsteps when the Veil broke. On his ledger you have not crossed the border yet, and only the dead keep marching.* (40 w) |

---

*Document maintained by development team. Created: 2026-11-13. Wave 1 deliverable of
`20_Story_and_Lore_Plan.md`; implements D-G05. Canon changes require an entry in
`00_Index_and_Decision_Log.md` §6. In-game text drafts: §8 (Wave 0).*
