# The print XML for external tools

Chummer builds one XML document per print. The character sheets read it, and so
do the stylesheets in `export/`. This page is the contract for tools that read
the same document.

## Getting the file

Open a character in career mode, choose *File > Export*, and select
*XML for external tools*. That stylesheet passes the document through without
renaming, adding or removing anything.

The exported file:

- starts with the declaration `<?xml version="1.0" encoding="utf-8"?>`
- is UTF-8 without a byte order mark
- holds line breaks inside a text as CR LF, which an XML parser reads as LF

## The root element

```xml
<characters lang="en-us" schemaversion="15" decimalseparator="." groupseparator=",">
```

| Attribute | Meaning |
| --- | --- |
| `lang` | the program language the translated fields are in, such as `en-us`, `de` or `fr` |
| `schemaversion` | version of this contract, a whole number |
| `decimalseparator` | the decimal separator of the numbers in the document |
| `groupseparator` | the thousands separator, used in `totalkarma` only |

After a language change, restart Chummer before exporting. Until then `lang`
names the new language while the texts can still be in the old one.

`characters` holds one `datastate`, see [The state of the data files](#the-state-of-the-data-files),
and then one `character` per printed character. An export always has exactly one
`character`.

## Rules

- **Additive.** No element is renamed, moved or removed. New information comes
  as a new element or attribute.
- **The version counts up** with every change to the document, see the table
  below. A reader can ignore a newer version: what it knows is still there.
- **`guid`** is the id of one entry of the character. It is unique within the
  print and stays the same when the character is saved and loaded. Two copies of
  the same item have different ids. For exceptions, see below.
- **`parentguid`** is the `guid` of the entry this one is in, such as the weapon
  of an accessory. It is empty for an entry directly on the character.
- **No `guid`**: `attribute`, `skill`, `contact`, `spirit`, `martialart`, `focus`
  and `improvement`.
  `martialartadvantage`, `stackedfocus` and `expense` have a `guid` but no `parentguid`.
- **`sourceid`** is the key of the entry in the data files, see below. It is
  empty for an entry the data files do not have, such as a spell, a lifestyle or
  a natural weapon the user built. That holds even if it has the name of an
  entry in the data files.
- **No `sourceid`**: `attribute`, `skill`, `contact`, `spirit`, `focus`,
  `stackedfocus`, `improvement` and `expense`.
- **English next to translated.** A translated field gets its English value in
  a second element with the suffix `_english` right after it, such as `name` and
  `name_english`. It holds the text or code of the data files, so it is the same
  in every program language. See [English values](#english-values).
- **Numbers** follow the Windows number format, not `lang`: a German program on
  an English Windows writes `0.5`. Decimals occur in `ess`, `pointsperlevel`,
  `totalpoints`, the `base` of the attribute `ESS`, and in `essence`, `esscost` and
  `powerpoints`. Read them with the two separators on the root.
- **`capacity`** is not a number but an expression from the data files, such as
  `Rating * 0.5` or `[2]`. Its decimals always use a point.
- **Dates** occur in `expense`. `date` follows the Windows date format, so day
  and month can be swapped. Read `date_iso` instead, such as
  `2026-03-04T13:30:00`, in local time.
- **Booleans** are `True` and `False`.
- **Lists** sit in a container element, such as `gears` around `gear`. An empty
  list is an empty container, with the exceptions below.
- **Underbarrel weapons** are not in a list container. A weapon has one
  `underbarrel` element per underbarrel weapon, each around one `weapon`.
- **`isammo`** on a gear is `True` when the gear is in the category Ammunition.

## English values

- **Without additions.** `name_english` is the plain name. `name` can carry more:
  the attributes of a cyberlimb, `Bonded Foci` on a bonded focus, `Limited` or
  `Extended` on a spell.
- **`grade_english`** is the code of the grade of an implant. It starts with
  `Standard`, `Alphaware`, `Betaware` or `Deltaware`. A blank and
  `(Second-Hand)`, then a blank and `(Adapsin)` can follow.
- **`attribute_english`** in `skill` is the attribute code, such as `AGI`.
- **`mode_english`** holds the codes `SS`, `SA`, `BF`, `FA` and `Special`, separated
  by `/`.
- **`source_english` and `page_english`** name the English book and its page. A
  translated book can have another code and other page numbers.
- **`extra_english`** is the choice made for the entry, such as a skill. A text the
  user typed, or that was chosen in another program language, stays as it is. The
  same holds for the names of knowledge skills.
- **`extra_english` of the quality `Mentor Spirit`** is the name of the mentor
  spirit, and that of `Paragon` the name of the paragon. The print has nothing
  else about them. Their category is in `data/mentors.xml` and
  `data/paragons.xml` under that name, which is unique.
- **An aerodynamic grenade** has a suffix in the program language in which it was
  bought, even in `name_english`. The same holds for `currentammo_english` and
  `ammoslot1_english` to `ammoslot4_english` of a weapon loaded with it.
- **`quality_english`** of a lifestyle stands next to its `quality` in the list
  `qualities`. Count the `quality` elements, not all children.
- **`drainattributes`** in `character` holds the attributes of the drain or fading
  test, such as `WIL + CHA`, without the value that `drain` adds.
- **A character without a name** has a text in the program language as `name`.

## Attributes

| Element | Meaning |
| --- | --- |
| `base` | the value without modifiers; for `ESS` the Essence left |
| `total` | the augmented value, with modifiers and cyberlimbs; this is the one the character uses |
| `min`, `max` | minimum and maximum of the metatype, with modifiers |
| `aug` | the augmented maximum, the highest `total` possible |

## Essence

`essence` in `character` shows how the Essence of the character comes about.

| Element | Meaning |
| --- | --- |
| `base` | the Essence the metatype starts with, `6` for most |
| `modifier` | what the improvements of type `Essence` come to, see [Adding up](#adding-up) |
| `cyberwareloss`, `biowareloss` | what the implants of that kind take off |
| `holeloss` | what an `Essence Hole` takes off |
| `total` | the Essence left, the same as `base` of the attribute `ESS` |

- **`total`** is `base` plus `modifier` minus the three losses. With an enabled
  improvement of type `CyborgEssence` it is always `0.1`.
- **Qualities** change the Essence in two ways. Both are in `improvements` too, where
  `sourceguid` names the quality:
  - Directly, such as `Infected: Vampire` with -1 or `True Drake` with 2. That is
    `modifier`.
  - Through the cost of the implants, such as `Sensitive System`, `Type O System` or
    `Ronin (Cyberware)`. That is in `esscost` of each implant, see below.
- **`cyberwareloss` and `biowareloss`** are the amounts taken off: the lower of the two
  is already halved.
- **Only implants directly on the character count.** An implant under `children`,
  or in a vehicle, has an `ess` too, but it takes nothing off.

`esscost` in `cyberware` holds the parts of its `ess`:

| Element | Meaning |
| --- | --- |
| `base` | the cost from the data files at the `rating` of the entry |
| `grade` | multiplier of the grade, such as `0.8` for Alphaware |
| `quality` | multiplier from `CyberwareEssCost` or `BiowareEssCost`, `1` without one and for genetech |
| `basicbioware` | multiplier from `BasicBiowareEssCost`, `1` for anything but basic bioware |
| `suite` | part taken off: `0.1` in a cyberware suite, otherwise `0` |
| `discount` | part taken off for the discount the user set, such as `0.25` for 25 percent |
| `sensitivesystem` | `2` for cyberware if the character has `SensitiveSystem`, doubled again for each further one, otherwise `1` |

The multipliers do not multiply each other, they add up what they take off:

```
ess = base * (grade + quality + basicbioware - 2 - suite - discount) * sensitivesystem
```

The result is rounded to 2 decimals, or to 4 if the character's settings say so. A half
is rounded up.

## Power points

`powerpoints` in `character` has the power points of an adept.

- **`total`** is the Magic attribute, for a mystic adept only the part set aside for
  the adept, plus the improvements of type `AdeptPowerPoints`.
- **`used`** is the sum of `totalpoints` of all `power` entries. It can be higher than
  `total`.
- **The power points of a free spirit** are not in the print.

These elements of a `power` explain its `totalpoints`:

| Element | Meaning |
| --- | --- |
| `levels` | `False` for a power that is bought once. Its `rating` is then `0`, but it counts as 1 |
| `maxlevel` | highest `rating`, `0` when only the Magic attribute limits it or the power has no levels |
| `discountadeptway` | `True` if the power costs 25 % less for the way of the adept |
| `discountgeas` | `True` if the power costs 25 % less for a geas |

`totalpoints = rating * pointsperlevel * (1 - discounts)`

- **Both discounts** together are 50 %.
- **A power that raises an attribute** can cost more, such as `Improved Physical
  Attribute`: each level above the natural maximum of the attribute counts twice.
  `Improved Reflexes` is an exception and never does.

## Foci

`foci` in `character` lists the bonded foci as `focus` and all stacked foci, bonded or
not, as `stackedfocus`. A focus that is neither is a `gear` only.

| Element | Meaning |
| --- | --- |
| `gearguid` | `guid` of its `gear` in the print, which has the name and the cost |
| `rating` | the Force, for a stack the sum of its foci |
| `bonded` in `stackedfocus` | whether the stack is bonded |
| `gears` in `stackedfocus` | the foci in the stack, which are not in the `gears` of the character |

- **Do not use `bonded` of a `gear` in a stack.** It is `True` even if the stack is not
  bonded, and `name` has the addition `Bonded Foci`. The `gear` of the stack
  itself always has `False`.
- **The cost of the stack** includes its foci.
- **What a focus is for** is in its `gear`: the spell category in `name_english`, such as
  `Sustaining Focus (Health)`, the weapon of a `Weapon Focus` in `extra_english`. That
  is a text the user typed, and it can be empty. No focus names a single spell.

## Damage of a weapon

`damagedata` in `weapon` holds the parts of `damage_english`, the damage with
Strength, modifications and the loaded ammunition. `8P(f) (-1/m)` gives
`value` 8, `type` `P`, `flechette` `True` and `falloff` -1.

| Element | Meaning |
| --- | --- |
| `parsed` | `False` when `damage_english` has no parts to read, see below |
| `value` | the Damage Value |
| `type` | `P` physical, `S` stun or `P or S`, empty when the data files name none |
| `element` | `ELECTRICITY` for `(e)`, otherwise empty |
| `flechette` | `True` for `(f)` |
| `falloff` | change of the Damage Value per meter, such as `-2`, empty for none |
| `strengthbased` | `True` when `rawdamage` depends on Strength |
| `strengthoffset` | the number `rawdamage` adds to half the Strength, such as `1` for `(STR/2+1)P` |

- **`parsed` = `False`** leaves `value`, `type`, `element` and `falloff` empty and
  `flechette` `False`. Show `damage_english` instead. These weapons have it:
  - a text such as `Grenade`, `Special` or `as round`
  - a radius, such as `6S (10m Radius)`
  - two Damage Values in `rawdamage`, such as `16P/20P (-1/m)`, see
    [Known exceptions](#known-exceptions)
- **`strengthbased` and `strengthoffset`** describe `rawdamage`, whatever
  `parsed` says. `value` already has the Strength in it.
- **`strengthoffset` is empty** without Strength and for any formula but half the
  Strength, such as `(min(STR,8)+2)P` of a bow in an old save.
- **No other element** has a code: the data files name none for a weapon.
- **Gel rounds** are not marked. Their name is in `currentammo_english`.

## Armor penetration and recoil of a weapon

`ap` and `rc` in `weapon` are the results. `rawap` and `rawrc` are the values saved
with the weapon, before the program adds the loaded ammunition, accessories,
modifications and the bonuses of the character.

| Element | Meaning |
| --- | --- |
| `rawap` | armor penetration as in the data files, such as `-4`, `+5`, `-half`, or `-` for none |
| `rawrc` | recoil compensation as saved, such as `2`, `-1`, or `(1)` for removable parts only |

- **Both are texts.** `rawap` can hold two values, such as `-2/-6`, or a word, such as
  `Missile` or `special`. `rawrc` can hold a fixed value and the total with the
  removable parts, such as `2(3)`. `rc` starts from the number in the parentheses.
- **`rawrc` of an old save** can differ from the data files, which have no parentheses
  for a weapon today. It can already hold parts with `included` = `True`: an old
  `HK 227-X` has `(1)` for its stock. `rc` then counts the stock twice, and `rawrc`
  keeps it when a tool switches the stock off.
- **`rawap` is English** in every program language, like `ap_english`.
- **Ammunition with `apreplace`** replaces the value, see
  [The weapon bonus of ammunition](#the-weapon-bonus-of-ammunition). Modifications
  and the bonuses of the character then do not count either.
- **A weapon with `(f)` in `rawdamage`** has two rules of its own for `ap`:
  - Ammunition with `(f)` in its `weaponbonus` does not change it.
  - Other ammunition with `Flechette` in `name_english` lowers it by 5, whatever its
    `ap` and `apreplace`.
- **A `rawap` that is not one number**, such as `-half` or `-2/-6`, is printed as
  `ap_english` unchanged: neither ammunition nor modifications count. `-` counts as 0.

## Ammunition of a weapon

`ammooptions` holds the parts of `ammo_english`, one `ammooption` per way to feed
the weapon. `2x50(d) or belt` gives two of them.

| Element | Meaning |
| --- | --- |
| `count` | number of clips or barrels, `1` for most weapons |
| `rounds` | rounds or charges in each of them, empty when the data files name no number |
| `feed` | code of the feed, see below |

- **`feed`** is `b` break action, `c` clip, `cy` cylinder, `d` drum, `m` internal
  magazine, `ml` muzzle loader, `battery`, `belt`, `box`, `external source`,
  `Energy` or `Special`. It is empty when the data files have the number alone.
- **The options are alternatives**, except `Energy`: that weapon needs its clip and
  the energy.
- **No option** means that the weapon uses no ammunition, such as a sword.
- **`activeammoslot`** is the number of the slot `currentammo` comes from. It is not
  saved: after loading a character it is `1`.
- **`ammoslot1_guid` to `ammoslot4_guid`** are the `guid` of the `gear` loaded in
  the slot. They are empty when the slot is empty or the gear is gone, so the gear
  is always in the same print.
- **`ammoslot1_remaining` to `ammoslot4_remaining`** are the rounds left in the slot.
  A slot can have rounds without a `guid`, such as one fed by an external source.
- **Loaded rounds and `qty`.** Reloading takes the rounds out of the `qty` of the
  ammunition. A `Spare Clip` or `Ammo Drum/Box` without more rounds than the weapon
  takes is different: its `qty` goes down by one, and the `qty` of the ammunition in
  it stays, as it counts per clip. The `guid` of the slot still names the ammunition.
  One with more rounds leaves its stack: it is a `gear` of its own with `qty` 1, and
  the rounds come out of the `qty` of the ammunition in it.
  A `Flamethrower Tank` goes down by one for a full load, whatever the number of
  `rounds`. Only a tank that is still full is put back.

## Parts of a weapon

A `weapon` can have `accessory` and `weaponmod` entries and underbarrel weapons.
The user can switch each of them off.

- **`installed` = `False`** marks a part that is switched off. It is still listed,
  with its own values such as `rc`.
- **These values of the weapon leave such a part out**: `damage`, `ap`, `rc`,
  `conceal` and `dicepool`. An underbarrel weapon changes `conceal` only, by 4.
- **These count every `weaponmod`, switched off or not**: `ammo`, `ammooptions`,
  `mode`, `ranges` and `cost`. `cost` counts every accessory and underbarrel weapon
  as well.
- **`included`** = `True` marks an accessory or mod that came with the weapon. It
  counts like any other, but `cost` leaves it out, and so does `ammo` for
  `Additional Clip`.
- **`installed` of any other weapon** is `True`.
- **`dvbonus` and `apbonus`** in `weaponmod` are added to the damage and the armor
  penetration of the weapon, `0` for none. They do not count in these cases:
  - `dvbonus`: the loaded ammunition has a `damagereplace`, or `rawdamage` is a text such
    as `Grenade` or has a radius, such as `6S (10m Radius)`.
  - `apbonus`: see [Armor penetration and recoil of a weapon](#armor-penetration-and-recoil-of-a-weapon).
- **`rcgroup`** is the recoil group of the part, `1` to `5`, or `0` for none. With the
  option for restricted recoil:
  - Only the highest `rc` of each group counts. Accessories and modifications share
    the groups.
  - A `Foregrip` and a `Sling` together count at least 2 for group 1.
  - Parts with `0` add up. Without the option, all parts do.
- **Another option adds Strength to `rc`**: 1 from 6, 2 from 10, 3 from 14 and 4 from 18.
  It leaves out a weapon mounted on a vehicle.
- **The print does not say** which of the two options are on. Both are on in the
  settings that come with the program.
- **A part in an old save** can have `rcgroup` `0` although the data files name a group.
  The program then counts it like any part without one.

## Skill of a weapon

`skill` in `weapon` is the name of the active skill `dicepool` is made from. The
character may not have it.

- **`useskill`** is the skill the data files name for this weapon. It is empty for most
  weapons, then the category decides. `skill` already takes it into account.
- **`Exotic Melee Weapon` and `Exotic Ranged Weapon`** are several skills, told apart by
  their specialization. It has to be the `name` or `name_english` of the weapon. For a
  flamethrower it is `Flamethrowers`, for a laser `Laser Weapons`, or their translation.
- **A weapon on a vehicle** has the skill for using it by hand, not `Gunnery`.

## Spells

| Element | Meaning |
| --- | --- |
| `category_english` | category in the data files, such as `Combat` |
| `type_english` | `P` physical or `M` mana |
| `rangecode` | `T` touch, `LOS` line of sight or `LOI` line of influence |
| `area` | `True` when the range has the addition `(A)`, see below |
| `range_english` | both in one text, such as `LOS (A)` |
| `damage_english` | `P` physical, `S` stun, empty for a spell without damage |
| `duration_english` | `I` instant, `S` sustained or `P` permanent |
| `descriptors_english` | descriptors, separated by a comma and a blank |
| `dv_english` | drain value, such as `(F÷2)+3` |
| `drainbase` | the part in parentheses, with `/` for the division |
| `drainoffset` | the number added to it, `0` for none |
| `limited` | `True` for the limited version of the spell |
| `extended` | `True` when the spell was learned with the option *Extended* |

- **The letter `P`** means something else in `type_english`, `damage_english` and
  `duration_english`.
- **`drainbase`** is `F/2` for most spells. `F` is the Force. For the others it is
  `Damage Value`, `Overflow damage`, `Toxin DV`, `Disease DV` or
  `Radiation Power`, a value known only when the spell is cast.
- **`area` describes the range only.** Most area detection spells, such as
  `Detect Enemies`, have the range `T` and name their area in the descriptors.
  Others, such as `Flash`, have it in the range only. To find every spell with an
  area, also look for `Area` and `Extended Area` in `descriptors_english`.
- **`extended` is `False`** for a spell that is extended in the data files already,
  such as `Detect Enemies, Extended`. Its descriptors have `Extended Area`.
- **A spell with `extended` = `True`** already has its changes in the print: 2 more in
  `drainoffset` and `dv_english`, and `Extended Area` in the descriptors.
- **`Elemental`** in the descriptors does not say which element. The data files do, see
  [Element of a spell](#element-of-a-spell). The print has it only where the user
  types it, in `extra_english`.
- **A health spell the user built** in a translated program can have the words
  `Damage Value` in that language, if it was saved by an older version.

## The key of a data entry

The data files have no ids, so `sourceid` is built from the entry itself. A tool
can build the same key from the files in `data/`:

```
<collection>|<tag>|<category>|<name>
```

For example, `spells|spell|Combat|Manabolt`.

- **The parts** are the names of the two elements around the entry and the texts
  of its `category` and `name`, always in English.
- **An entry without a `category`** keeps the empty part, as in
  `powers|power||Astral Perception`.
- **A metavariant or a martial art advantage** adds its own tag and name to the
  key of the entry it is in, as in
  `metatypes|metatype|Metahuman|Elf|metavariant|Dryad`.
- **`metatype_sourceid` and `metavariant_sourceid`** in `character` hold the keys
  of the character's metatype and metavariant. The second is empty for none.
- **No normalization.** Compare keys as a whole, character by character. No name
  or category contains `|`, stray blanks or decomposed Unicode characters.
- **Unique** over all data files. The grades of cyberware and bioware are the
  exception, they get no key.
- **A suffix in the name** is not part of the key. Some metamagics and echoes
  carry the user's choice, such as `Attunement (Animal) (Cheetah)`. The suffix of
  an aerodynamic grenade is in the program language, even in `name_english`.
- **The category is the one in the data files.** It can differ from the
  `category` of an item from an old save.
- **A key changes** when the entry is renamed or gets another category. The
  changelog names such entries. Fall back to the English name for an unknown key.
- **Custom content** builds its keys the same way. It can repeat a key.

## The state of the data files

`datastate` tells whether the data files of a tool have the same entries as those
of the program that wrote the document:

```xml
<datastate>
  <datafile name="armor.xml" keyhash="(64 hexadecimal digits)" />
  <mergedfile name="custom_mine_armor.xml" />
</datastate>
```

- **`datafile`** stands for one file in `data/` that comes with the program.
- **`keyhash`** is built from the keys of all entries of that file, as described
  above, with those of the metavariants and the martial art advantages:
  1. Sort the keys by their UTF-16 code units, as `sort()` does in JavaScript.
  2. Join them with a line feed, without one at the end.
  3. Take the SHA-256 of that text in UTF-8, in lower case hexadecimal digits.
- **It shows changed keys only**: an entry that is new, gone, renamed or in another
  category. A changed price or damage does not change it.
- **`ranges.xml`** has no keys. Its `keyhash` is that of an empty text.
- **`mergedfile`** is a file of the user in `data/`, whose name starts with `custom`
  or `override`. Only files that Chummer merges into a data file are listed, so none
  for `improvements.xml`. Their entries are not in any `keyhash`, so an entry of the
  character can be missing in the data files of the tool.

## Fields of the data files for external tools

Chummer decides some things by the name of an entry. The data files have a field
for each of these rules, so that a tool does not have to know the names. `element`
and `vision` are from the books, Chummer does not use them. The print does not
repeat the fields: find the entry with its `sourceid`.

| Field | File | Meaning |
| --- | --- | --- |
| `formfitting` | `armor.xml` | form-fitting body armor, see [Armor worn together](#armor-worn-together) |
| `ammocontainer` | `gear.xml` | a clip or drum for ammunition, see [Ammunition of a weapon](#ammunition-of-a-weapon) for its `qty` |
| `ammotank` | `gear.xml` | one of it fills the weapon, see [Ammunition of a weapon](#ammunition-of-a-weapon) for its `qty` |
| `ammofor` | `gear.xml` | the weapons this ammunition can be loaded into, see [Ammunition and weapons](#ammunition-and-weapons) |
| `smartlink` | `weapons.xml` | an `accessory` or `mod` that makes the weapon a smartgun |
| `element` | `spells.xml` | an element of a combat spell, see [Element of a spell](#element-of-a-spell) |
| `vision` | eight files | the vision modes the entry gives, see [Vision modes](#vision-modes) |

- **`feed` on `ammocontainer`** is a `feed` of [`ammooption`](#ammunition-of-a-weapon).
  The ammunition inside is offered only to a weapon with that feed. Without the
  attribute it is offered to every weapon the ammunition fits.
- **The field says what Chummer does**, which can differ from the book. `element`
  and `vision` say what the book says.
- **An entry the user built** has no `sourceid` and so none of these fields.
- **Custom content** of the user can lack the fields.

- **`smartlink` is not in the `weapon` itself.** A weapon with a smartgun system built
  in lists the `accessory` or `mod` in its data entry and in the print.

### Ammunition and weapons

`ammofor` has one of three forms:

```xml
<ammofor><category>Missile Launchers</category></ammofor>
<ammofor><weapon>Howitzer</weapon></ammofor>
<ammofor select="weaponcategory" />
```

- **`category`** is a weapon category of `weapons.xml`, in English. There can be
  more than one. Ignore other elements, they can be added later.
- **`weapon`** is the `name` of a single weapon in `weapons.xml`, in English. There
  can be more than one. The ammunition category does not matter for it.
- **`select="weaponcategory"`**: the user picks the category when buying the
  ammunition. It is the `extra_english` of the `gear` in the print.
- **Compare a category with the ammunition category of the weapon.** That is its
  `ammocategory` in `weapons.xml`. Without one it is its `category`, less the word
  `Cyberware` at the start.
- **`Grenade Launchers`, `Missile Launchers` and `Mortar Launchers`** take only
  ammunition that names them in a `category`, not one the user picked.
- **Gear in the category `Ammunition` without `ammofor`** is not offered for any
  weapon when reloading.

### Element of a spell

Every spell in `spells.xml` with the descriptor `Elemental` has at least one
`element`, in one of two forms:

```xml
<element>FIRE</element>
<element select="text" />
```

- **The codes** are `ACID`, `BLAST`, `ELECTRICITY`, `FIRE`, `ICE`, `LIGHT`, `METAL`,
  `SAND`, `SMOKE`, `SOUND` and `WATER`. Ignore others, they can be added later.
- **A spell can have two elements.** `Firewater` and `Napalm` have one `element` for
  `FIRE` and one for `WATER`. Their order has no meaning.
- **`select="text"`**: the user types the element when learning the spell, as for
  `[Element] Grenade`. It is the `extra_english` of the `spell` in the print, as
  free text without a code.
- **Spells without the descriptor** have no `element`, even if the user types one,
  as for `[Elemental] Wall`.

### Vision modes

An entry that lets its owner see in another way has a `vision`, in one of three
forms:

```xml
<vision><mode>LOWLIGHT</mode></vision>
<vision select="text" />
<vision type="effect"><mode>LOWLIGHT</mode></vision>
```

- **The files** are `bioware.xml`, `critterpowers.xml`, `cyberware.xml`, `gear.xml`,
  `powers.xml`, `qualities.xml`, `spells.xml` and `weapons.xml`, there only in a `mod`.
- **The codes** are `LOWLIGHT`, `THERMOGRAPHIC`, `ULTRASOUND` and `FLARECOMP`. There
  can be more than one `mode`. Ignore other codes, they can be added later.
- **`select="text"`** is on the critter power `Enhanced Senses` and the adept power
  `Improved Sense`. The sense is free text in the `extra_english` of the entry in the
  print, such as `Low-Light Vision, Smell`. It can also name no vision mode at all.
- **A metatype has no `vision`.** Its sight is a `quality` of the character, such as
  `Low-Light Vision`.
- **Goggles, helmets and cybereyes have none either.** The mode is on what is built in,
  which the print lists inside them.
- **The mode of a weapon camera** belongs to the weapon, not to the character.
- **`type="effect"`** is on the spells `Night Vision` and `Thermographic Vision`. They
  give the mode to their target, and only while they are sustained. A character who
  knows the spell does not have the mode.
- **`Echolocation` and `Thermosense Organs` have no `vision`**: by the book neither is
  a vision mode. Together with `Vocal Range Enhancer` and hearing enhancement,
  `Echolocation` works like ultrasound. The quality `Biosonar` is all three in one.

### Armor worn together

`b` and `i` of an armor in the data files can start with a `+`. The print has the
number without it. Chummer adds up the worn armor like this, for `b` and `i` alone:

1. Take the highest value without a `+`. Leave out `formfitting` armor.
2. Add up the values with a `+` in the category `Clothing`. If the sum is higher,
   it replaces the value from step 1.
3. Add all other values with a `+`.

`armorb` and `armori` in `character` are the results, with the improvements
`BallisticArmor` and `ImpactArmor` added. For the encumbrance, `formfitting` armor
counts half, rounded down.

## Improvements

`improvements` in `character` lists every effect on the character, one
`improvement` each. Choices are resolved: a bonus to a skill of the user's
choice names that skill. They are grouped by `source`, in the order of the table
under [Sources](#sources), and then by the entry that grants them.

**The other values in the print already include the improvements.** Use the list
to show or switch single effects, not to add them to a total.

| Element | Meaning |
| --- | --- |
| `type` | what is improved, see [Types](#types) |
| `target` | which skill, attribute or other thing of that type, empty for none |
| `exclude` | skills or skill categories the bonus does not apply to, separated by commas |
| `value` | the bonus, with the rating of its source already in it |
| `min`, `max` | change of the minimum and maximum |
| `aug` | bonus to the augmented value of an attribute |
| `augmax` | change of the augmented maximum |
| `unique` | group in which not everything adds up, see [Adding up](#adding-up) |
| `addtorating` | `True` when the bonus goes to the rating of a skill, not to its dice pool |
| `enabled` | `False` when the improvement is switched off and does not count |
| `custom` | `True` when the user created it by hand |
| `source` | kind of thing that grants it, see [Sources](#sources) |
| `sourceguid` | `guid` of the entry that grants it, empty if it is not an entry |
| `sourcename` | name of the source, only if `sourceguid` is empty |

- **`target` is English**, as in the data files. The exceptions are texts in the
  language of the program when the choice was made, or typed by the user: the
  targets of `Text`, `Restricted` and `AddSprite`, and the specialization of an
  exotic skill.
- **An attribute with the suffix `Base`**, such as `AGIBase`, changes the value
  that the other bonuses add to.
- **There are no conditions.** A bonus that applies only in some situations is
  either not in the list or looks like any other.

### Adding up

Take the improvements with `enabled` = `True` that have the same `type`,
`target` and `addtorating`. Then:

1. Leave out those with `custom` = `True`.
2. Add up the values with an empty `unique`.
3. For each other `unique`, add its highest value only.
4. If there is a `precedence0`, its highest value replaces the sum. Otherwise, if
   there is a `precedence1`, the sum of all `precedence1` replaces it. In both
   cases, the sum from step 2 stays if it is higher, unless the character uses
   the house rule that precedence always wins.
5. Add the improvements left out in step 1, by steps 2 and 3 only.

Exceptions:

- **`Attribute`**: the steps are for `aug`. All `min`, `max` and `augmax` add up,
  whatever their `unique`. The source `ArmorEncumbrance` always counts in full.
- **The dice pool of a skill** takes `Skill`, `SkillGroup`, `SkillCategory`,
  `SkillAttribute` and `EnhancedArticulation` together:
  - Only `Skill`, `SkillCategory` and `SkillAttribute` have groups, and `Skill` not
    for an exotic skill.
  - The highest `precedence2` is added like any other group.
  - In step 4, the precedence replaces the sum even if it is lower.
  - Custom improvements add up, but a `Skill` with a `unique` does not count.
- **`addtorating` = `True`**: all add up.
- **`SpellCategory`**: step 4 does not apply.
- **`Reach`, `UnarmedDV`, `WeaponCategoryDV`**, and `UnarmedAP` on the unarmed
  attack, all add up.
- **Percent that remains**: 90 takes off 10 percent. Several such improvements add
  their reductions, whatever their `unique`: 90 and 80 leave 70 percent.
- **A type without a number**, such as `Smartlink`, has the `value` 0. One enabled
  improvement is enough.

### Types

| `type` | `target` | Effect |
| --- | --- | --- |
| `Skill` | skill, or `<skill> (<specialization>)` for an exotic one | `value` on the dice pool, `max` on the highest rating |
| `Attribute` | attribute, such as `AGI` | `min`, `max`, `aug` and `augmax`, `value` is 0; with `unique` = `enableattribute` it unlocks MAG or RES |
| `Text` | the chosen text, weapon or spell | no effect, it records a choice |
| `BallisticArmor` | | ballistic armor |
| `ImpactArmor` | | impact armor |
| `Reach` | | reach of melee weapons |
| `Nuyen` | | nuyen at character creation |
| `Essence` | | the character's Essence |
| `Reaction` | | not used |
| `PhysicalCM` | | boxes of the physical condition monitor |
| `StunCM` | | boxes of the stun condition monitor |
| `UnarmedDV` | | damage of the unarmed attack |
| `SkillGroup` | skill group | dice pool of its skills but those in `exclude` |
| `SkillCategory` | skill category | dice pool of its skills but those in `exclude` |
| `SkillAttribute` | attribute | dice pool of its skills but those in `exclude` |
| `InitiativePass` | | initiative passes |
| `MatrixInitiative` | | Matrix initiative |
| `MatrixInitiativePass` | | Matrix initiative passes; from the source `Gear` it does not count for a character with Resonance |
| `LifestyleCost` | | percent added to the cost of a lifestyle |
| `CMThreshold` | | added to the 3 boxes of damage per wound modifier |
| `EnhancedArticulation` | | dice pool of Physical Active skills linked to BOD, AGI, REA or STR |
| `WeaponCategoryDV` | weapon category or the skill of the weapon | damage of these weapons |
| `CyberwareEssCost` | | percent of the Essence cost of cyberware that remains |
| `SpecialTab` | `Magician`, `Adept`, `Technomancer`, `Critter` or `Initiation` | unlocks these rules |
| `Initiative` | | initiative |
| `Uneducated` | | the quality of that name |
| `LivingPersonaResponse` | | response of the Living Persona |
| `LivingPersonaSignal` | | signal of the Living Persona |
| `LivingPersonaFirewall` | | firewall of the Living Persona |
| `LivingPersonaSystem` | | system of the Living Persona |
| `LivingPersonaBiofeedback` | | biofeedback filter of the Living Persona |
| `Smartlink` | | the character has a smartlink |
| `BiowareEssCost` | | percent of the Essence cost of bioware that remains |
| `GenetechCostMultiplier` | | percent of the nuyen cost of genetech that remains |
| `BasicBiowareEssCost` | | percent of the Essence cost of basic bioware that remains |
| `TransgenicsBiowareCost` | | percent of the nuyen cost of transgenics that remains |
| `SoftWeave` | | Strength reduces the armor that counts for encumbrance |
| `SensitiveSystem` | | cyberware costs twice the Essence |
| `ConditionMonitor` | | the current wound modifier |
| `UnarmedDVPhysical` | | the unarmed attack does physical damage |
| `MovementPercent` | | percent added to the movement on the ground |
| `Adapsin` | | the character has Adapsin |
| `FreePositiveQualities` | | build points of positive qualities that are free |
| `FreeNegativeQualities` | | build points of negative qualities that do not count |
| `NuyenMaxBP` | | build points that can be spent on nuyen |
| `CMOverflow` | | boxes of the physical overflow |
| `FreeSpiritPowerPoints` | | power points of a free spirit |
| `AdeptPowerPoints` | | power points of an adept |
| `ArmorEncumbrancePenalty` | | added to the armor encumbrance penalty; negative reduces it |
| `Uncouth` | | the quality of that name |
| `Initiation` | | free initiate grades |
| `Submersion` | | free submersion grades |
| `Infirm` | | the quality of that name |
| `Skillwire` | | rating of the skillwires |
| `DamageResistance` | | damage resistance pool |
| `RestrictedItemCount` | | restricted items allowed at character creation |
| `AdeptLinguistics` | | the metamagic of that name |
| `SwimPercent` | | percent added to the swimming speed |
| `FlyPercent` | | percent added to the flying speed |
| `FlySpeed` | | flying speed; a negative number is a multiple of the movement on the ground |
| `JudgeIntentions` | | Judge Intentions pool |
| `LiftAndCarry` | | Lift and Carry pool |
| `Memory` | | Memory pool |
| `Concealability` | | concealability of all weapons |
| `SwapSkillAttribute` | attribute | its skills use the mental attribute in its place |
| `DrainResistance` | | drain resistance pool |
| `FadingResistance` | | fading resistance pool |
| `MatrixInitiativePassAdd` | | Matrix initiative passes on top of `MatrixInitiativePass` |
| `InitiativePassAdd` | | initiative passes on top of `InitiativePass` |
| `Composure` | | Composure pool |
| `UnarmedAP` | | armor penetration of the unarmed attack |
| `CMThresholdOffset` | | boxes of damage before the first wound modifier |
| `Restricted` | the licensed item | no effect, it records a choice |
| `Notoriety` | | notoriety |
| `SpellCategory` | spell category | dice pool of these spells |
| `ThrowRange` | | added to Strength for the range of throwing weapons |
| `SkillsoftAccess` | | the character can use knowsofts and linguasofts |
| `AddSprite` | the sprite | the character can compile this sprite |
| `BlackMarketDiscount` | | the character has the discount |
| `SelectWeapon` | | not used |
| `ComplexFormLimit` | | complex forms allowed at character creation |
| `SpellLimit` | | spells allowed at character creation |
| `QuickeningMetamagic` | | the character can quicken spells |
| `BasicLifestyleCost` | | percent added to the cost of a standard lifestyle |
| `ThrowSTR` | | added to Strength for the damage of throwing weapons |
| `IgnoreCMPenaltyStun` | | stun damage gives no wound modifier |
| `IgnoreCMPenaltyPhysical` | | physical damage gives no wound modifier |
| `CyborgEssence` | | Essence is fixed at 0.1 |
| `EssenceMax` | | the highest Essence, for the loss of Magic and Resonance |

### Sources

| `source` | Entry or `sourcename` |
| --- | --- |
| `Quality` | a `quality`; a name such as `Magician [15BP]` in some old saves |
| `Power` | a `power` |
| `Metatype` | the English name of the metatype, critter or vessel |
| `Cyberware` | a `cyberware` |
| `Metavariant` | the English name of the metavariant |
| `Bioware` | a `cyberware` that is bioware |
| `Nanotech` | not used |
| `Genetech` | not used |
| `ArmorEncumbrance` | `Ballistic Encumbrance` or `Impact Encumbrance` |
| `Gear` | a `gear` |
| `Spell` | a `spell` |
| `MartialArtAdvantage` | a `martialartadvantage` |
| `Initiation` | `Initiation` |
| `Submersion` | `Submersion` |
| `Metamagic` | a `metamagic` |
| `Echo` | a `metamagic` that is an echo |
| `Armor` | an `armor` |
| `ArmorMod` | an `armormod` |
| `EssenceLoss` | `Essence Loss` |
| `ConditionMonitor` | empty |
| `CritterPower` | a `critterpower` |
| `ComplexForm` | a `techprogram` or one of its options |
| `EdgeUse` | `edgeuse`, the Edge spent right now |
| `MutantCritter` | empty |
| `Cyberzombie` | `Cyberzombie Attributes` or `Cyberzombie Qualities` |
| `StackedFocus` | a `stackedfocus` |
| `AttributeLoss` | `Attribute Loss` |
| `Custom` | the name the user gave the improvement |

A source can be missing from the print, such as a hidden quality. Then no entry
has the `sourceguid`.

## The bonus block of an entry

`bonus` in an entry is the `bonus` block of its data entry, unchanged: the same
elements, attributes and English texts as in the files in `data/`.

- **The character is already calculated.** `improvements` lists the effects of the
  block with every choice and rating resolved. Use the block for what the list
  does not have, such as the formula behind a value.
- **It is the block from the time the entry was added.** In an old save it can
  differ from the data files of today.
- **These have it**: `armor`, `armormod`, `cyberware`, `gear`, `power`,
  `critterpower`, `metamagic` and the `mod` of a vehicle. It is missing when the
  entry has no bonus.
- **These never have it**, even if their data entry has one: `quality`, `spell`,
  `techprogram`, `programoption` and `martialartadvantage`. Chummer does not keep
  the block for them. Find it in the data files with the `sourceid`.

### Values in a bonus block

These rules hold for the blocks in the data files too.

| Form | Meaning |
| --- | --- |
| `2`, `-1`, `+2` | the number |
| `Rating`, `-Rating`, `Rating * 2`, `Rating div 2` | a formula, see below |
| `FixedValues(2,4,5)` | one number per rating: 2 at rating 1, 4 at rating 2, 5 at rating 3 |
| `8-natural` | only in `max` of `specificattribute`: 8 minus the maximum of the metatype |

- **A formula** is an XPath expression with `+`, `-`, `*`, `div` and parentheses.
  The result is rounded down, so `Rating div 2` is 1 at rating 3 and `-1.5` becomes
  `-2`.
- **`Rating`** is the `rating` of the entry. For a `metamagic` it is the grade of
  initiation or submersion. An entry without a rating, such as an `armor`, counts
  as 1. A `critterpower` does not print its rating.
- **Attribute codes**, such as `BOD` or `MAG`, are allowed in a formula and stand
  for the total value of the attribute. No data entry uses one today.
- **The attribute `precedence`** with the value `0`, `1` or `2` becomes the `unique`
  value `precedence0`, `precedence1` or `precedence2` of the improvement, see
  [Adding up](#adding-up). The attribute `unique` of the block becomes the `unique`
  of its other improvements.

### The bonus of a vehicle modification

The block of a `mod` in a vehicle has rules of its own. It never gives an
improvement. The values printed for the vehicle already include it, with the
exceptions below the table.

| Element | Meaning |
| --- | --- |
| `speed` | a factor such as `.2`, which adds 20 percent of the base value, or an amount with a `+` |
| `accel` | the same; an amount has two parts, walking and running: `+(Rating * 5)/+(Rating * 10)` |
| `armor` | a number or `Rating`; it replaces the armor of the vehicle, see below |
| `body`, `handling`, `devicerating` | a number that is added |
| `improvesensor` | the sensor is one step better |
| `selecttext` | the user enters a text |

- **`+` marks an amount**, even a negative one: `+-5` takes off 5.
- **Decimals** always use a point.
- **Several `armor` modifications** add up. Each counts up to twice the body of the
  vehicle, three times for a drone, or 20 if the character ignores the rules. The
  printed `armor` can therefore be lower than the ratings.
- **A modification with `included` = `True`** does not count, except for its
  `devicerating`.
- **A modification with `installed` = `False`** is switched off. It does not count
  either, except for its `devicerating` and `improvesensor`.

## The weapon bonus of ammunition

`weaponbonus` in `gear` is the block from the data files that changes the weapon
loaded with this gear, also unchanged.

| Element | Meaning |
| --- | --- |
| `damage` | number added to the damage value |
| `damagetype` | new damage type, such as `S` or `P(f)` |
| `damagereplace` | damage that replaces that of the weapon, such as `6S(e)` |
| `ap` | number added to the armor penetration |
| `apreplace` | armor penetration that replaces that of the weapon, such as `-half` |
| `rangebonus` | percent added to the range |
| `pool` | number added to the dice pool |

- **`weaponbonusdamage_english` and `weaponbonusap`** say the same in one text each.
  They start with a sign: `damage` 1 without a `damagetype` is `+1`, and a missing
  `damage` or `ap` is `+0`. A replacement is printed as it is, without a `+`.
- **`rangebonus` and `pool`** are in the block only.

## Elements that can be missing

| Element | Present when |
| --- | --- |
| `accessories`, `mods`, `underbarrel` in `weapon` | the weapon has at least one |
| `gears` in `accessory` and `cyberware` | it holds gear |
| `astralinit`, `astralip` in `character` | the character has the Magic attribute |
| `drain`, `drainattributes` in `character` | the tradition or stream is known to the data files |
| `powerpoints` in `character` | the character is an adept or a mystic adept |
| `expenses` in `character` | the option *Print Karma and Nuyen Expenses* is on |
| `notes` in an item | the option *Print Notes* is on |
| `signal`, `response`, `system`, `firewall`, `rating` in `attributes` | the character is an A.I., a technocritter or a protosapient; they stand next to the `attribute` elements |
| `total`, `min`, `max`, `aug`, `bp` in `attribute` | every attribute but `ESS`, which has only `name` and `base` |
| `firewall`, `system` in `gear` | the gear is a commlink or an operating system |
| `response`, `signal`, `processorlimit`, `conditionmonitor`, `active` in `gear` | the gear is a commlink |
| `capacity`, `location` in `gear` | the gear is neither of the two |
| `weaponbonusdamage`, `weaponbonusdamage_english`, `weaponbonusap`, `weaponbonus` in `gear` | the gear changes the weapon's values |
| `bonus` in an entry | the entry has a bonus and is of a kind that keeps it, see [The bonus block of an entry](#the-bonus-block-of-an-entry) |

## Entries that depend on options or state

- **Skills with rating 0** are listed only if the option
  *Print all Active Skills with total score higher than 0* is on.
  Knowledge skills are always listed.
- **Leadership and Arcana** get two extra `skill` entries each if the options
  *Print Leadership variation Skills* and *Print Arcana variation Skills* are
  on. Their names are the skill's name plus a suffix, such as
  `Leadership, Command`. They are not skills of their own.
- **Qualities** that Chummer hides, such as a bought-off metatype quality, are
  not listed.
- **Commlink upgrades** are not listed under `children` of a commlink. Their
  effect is in its `response`, `signal`, `firewall` and `system`.

## Known exceptions

- **Old saves** can lack the id of an entry. Such an entry gets a new `guid` each
  time the character is loaded, until the character is saved again.
- **The Living Persona** and the two entries under it have fixed ids, the same
  for every character.
- **Old saves** can hold entries with an empty `sourceid`:
  - The data files no longer have the name, such as `Wired Reflexes Rating 1`.
  - The entry is of another kind today: `Helmet` and `Full Body Armor Helmet` are
    an `armormod` in old saves and an armor in the data files.
  - Two entries of `gear.xml` share the name, such as `Microphone`, and the
    category in the save is neither of theirs.
- **The Living Persona**, the gear entry every technomancer gets, has no
  `sourceid`. Use `ispersona` to find it.
- **`response` of the Living Persona** holds two numbers, such as `5 (6)`.
- **`dicepool` of an exotic weapon** can be too low if the specialization of the
  skill was saved in a program language that is neither English nor the one of the
  print. The weapon then does not find its skill.
- **Two feeds separated by `/`**, such as `10(c)/15(c)`: a modification that
  changes the number of rounds changes the first one only. `Additional Clip`
  changes the `count` of the first one only, also with `or`: `2x30(c) or 45(c)`.
  `ammo` and `ammooptions` both show that.

- **Two Damage Values separated by `/`**, such as `16P/20P (-1/m)`: `damage` and
  `damage_english` show the first divided by the second, here `1P (-1/m)`. Read
  both values from `rawdamage`.

## Versions

| Version | Change |
| --- | --- |
| 1 | `lang`, `schemaversion`, `decimalseparator` and `groupseparator` on the root, `date_iso` in `expense` |
| 2 | `guid` and `parentguid` |
| 3 | `sourceid`, `metatype_sourceid` and `metavariant_sourceid` |
| 4 | `improvements` |
| 5 | an `_english` element next to every translated field but those of spells, `drainattributes`; the Living Persona is the same in every program language |
| 6 | in `spell` an `_english` element next to every translated field, `rangecode`, `area`, `drainbase`, `drainoffset`, `limited` and `extended` |
| 7 | in `weapon` `ammooptions`, `activeammoslot`, `ammoslot1_guid` to `ammoslot4_guid` and `ammoslot1_remaining` to `ammoslot4_remaining` |
| 8 | `bonus` in `armor`, `armormod`, `cyberware`, `gear`, `power`, `critterpower`, `metamagic` and the `mod` of a vehicle, `installed` in that `mod`, `weaponbonus` in `gear` |
| 9 | `installed` in `weapon`, `accessory` and `weaponmod` |
| 10 | `essence` and `powerpoints` in `character`, `esscost` in `cyberware` |
| 11 | `foci` in `character`, `levels`, `maxlevel`, `discountadeptway` and `discountgeas` in `power`, `skill` and `useskill` in `weapon` |
| 12 | `datastate` in `characters` |
| 13 | `damagedata` in `weapon` |
| 14 | `rawap` and `rawrc` in `weapon` |
| 15 | `rcgroup` in `accessory` and `weaponmod`, `dvbonus` and `apbonus` in `weaponmod` |
