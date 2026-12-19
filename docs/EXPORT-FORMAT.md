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
<characters lang="en-us" schemaversion="3" decimalseparator="." groupseparator=",">
```

| Attribute | Meaning |
| --- | --- |
| `lang` | the program language the translated fields are in, such as `en-us`, `de` or `fr` |
| `schemaversion` | version of this contract, a whole number |
| `decimalseparator` | the decimal separator of the numbers in the document |
| `groupseparator` | the thousands separator, used in `totalkarma` only |

After a language change, restart Chummer before exporting. Until then `lang`
names the new language while the texts can still be in the old one.

`characters` holds one `character` per printed character. An export always has
exactly one.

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
- **No `guid`**: `attribute`, `skill`, `contact`, `spirit` and `martialart`.
  `martialartadvantage` and `expense` have a `guid` but no `parentguid`.
- **`sourceid`** is the key of the entry in the data files, see below. It is
  empty for an entry the data files do not have, such as a spell, a lifestyle or
  a natural weapon the user built. That holds even if it has the name of an
  entry in the data files.
- **No `sourceid`**: `attribute`, `skill`, `contact`, `spirit` and `expense`.
- **English next to translated.** A translated field gets its English value in
  a second element with the suffix `_english`, such as `name` and
  `name_english`. Not every field has one yet. The Living Persona of a
  technomancer is an exception, see below.
- **Numbers** follow the Windows number format, not `lang`: a German program on
  an English Windows writes `0.5`. Decimals occur in `ess`, `pointsperlevel`,
  `totalpoints` and the `base` of the attribute `ESS`. Read them with the two
  separators on the root.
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

## Elements that can be missing

| Element | Present when |
| --- | --- |
| `accessories`, `mods`, `underbarrel` in `weapon` | the weapon has at least one |
| `gears` in `accessory` and `cyberware` | it holds gear |
| `astralinit`, `astralip` in `character` | the character has the Magic attribute |
| `drain` in `character` | the tradition or stream is known to the data files |
| `expenses` in `character` | the option *Print Karma and Nuyen Expenses* is on |
| `notes` in an item | the option *Print Notes* is on |
| `signal`, `response`, `system`, `firewall`, `rating` in `attributes` | the character is an A.I., a technocritter or a protosapient; they stand next to the `attribute` elements |
| `total`, `min`, `max`, `aug`, `bp` in `attribute` | every attribute but `ESS`, which has only `name` and `base` |
| `firewall`, `system` in `gear` | the gear is a commlink or an operating system |
| `response`, `signal`, `processorlimit`, `conditionmonitor`, `active` in `gear` | the gear is a commlink |
| `capacity`, `location` in `gear` | the gear is neither of the two |
| `weaponbonusdamage`, `weaponbonusdamage_english`, `weaponbonusap` in `gear` | the gear changes the weapon's values |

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
- **The Living Persona** has no `sourceid`. The biofeedback filter under it has one
  only if the program language is English.
- **The Living Persona**, the gear entry every technomancer gets, and the two
  entries under it have translated text in `name_english` and
  `category_english`. Use `ispersona` to find the entry.
- **`response` of the Living Persona** holds two numbers in an English print,
  such as `5 (6)`, and one number in a translated print.

## Versions

| Version | Change |
| --- | --- |
| 1 | `lang`, `schemaversion`, `decimalseparator` and `groupseparator` on the root, `date_iso` in `expense` |
| 2 | `guid` and `parentguid` |
| 3 | `sourceid`, `metatype_sourceid` and `metavariant_sourceid` |
