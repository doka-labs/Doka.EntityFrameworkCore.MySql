# Architecture decisions

Each record documents one decision of Doka.EntityFrameworkCore.MySql in the format described in
[MADR-PROFILE.md](MADR-PROFILE.md). The records are the `D-NNN-*.md` files in
this folder; status, dates, and relationships are read from the metadata of
each record.

[index.md](index.md) lists every record. `madr-check index write` generates it
and `index.json` from that metadata; neither is edited by hand.

New records start from [adr-template.md](adr-template.md).
