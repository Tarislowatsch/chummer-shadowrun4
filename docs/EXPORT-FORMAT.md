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
<characters lang="en-us" schemaversion="1">
```

| Attribute | Meaning |
| --- | --- |
| `lang` | the program language the translated fields are in, such as `en-us`, `de` or `fr` |
| `schemaversion` | version of this contract, a whole number |

`characters` holds one `character` per printed character. An export always has
exactly one.

## Rules

- **Additive.** No element is renamed, moved or removed. New information comes
  as a new element or attribute.
- **The version counts up** with every change to the document, see the table
  below. A reader can ignore a newer version: what it knows is still there.
- **English next to translated.** A translated field gets its English value in
  a second element with the suffix `_english`, such as `name` and
  `name_english`. Not every field has one yet.
- **Booleans** are `True` and `False`.
- **Lists** sit in a container element, such as `gears` around `gear`. An empty
  list is an empty container, with the exceptions below.
- **`isammo`** on a gear is `True` when the gear is in the category Ammunition.

## Elements that can be missing

| Element | Present when |
| --- | --- |
| `accessories`, `mods`, `underbarrel` in `weapon` | the weapon has one |
| `gears` in `accessory` and `cyberware` | it holds gear |
| `astralinit`, `astralip` in `character` | the character has the Magic attribute |
| `drain` in `character` | the tradition or stream is known to the data files |
| `expenses` in `character` | the option *Print Karma and Nuyen Expenses* is on |
| `notes` in an item | the option *Print Notes* is on |
| `total`, `min`, `max`, `aug`, `bp` in `attribute` | every attribute but `ESS`, which has only `name` and `base` |
| `firewall`, `system` in `gear` | the gear is a commlink or an operating system |
| `response`, `signal`, `processorlimit`, `conditionmonitor`, `active` in `gear` | the gear is a commlink |
| `capacity`, `location` in `gear` | the gear is neither of the two |
| `weaponbonusdamage`, `weaponbonusdamage_english`, `weaponbonusap` in `gear` | the gear changes the weapon's values |

## Versions

| Version | Change |
| --- | --- |
| 1 | `lang` and `schemaversion` on the root |
