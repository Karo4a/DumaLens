#!/usr/bin/env python3
"""Собирает урезанный архив голосований DumaLens по диапазону дат.

Архив vote-master.zip разложен по датам: vote-master/poll/ГГГГ-ММ-ДД/№.json.
Импортёр читает только такие записи, поэтому урезанный архив импортируется
как обычный: в базу попадут лишь голосования выбранных дат, а созывы
определяются по дате каждого голосования.

Пример: только VIII созыв (с 12.10.2021; архив заканчивается 13.03.2024):
    python trim-archive.py --zip vote-master.zip --from 2021-10-12 --out vote-master-viii.zip
"""

import argparse
import re
import sys
import zipfile
from datetime import date

ENTRY = re.compile(r"^vote-master/poll/(\d{4})-(\d{2})-(\d{2})/[^/]+\.json$", re.IGNORECASE)


def entry_date(name: str) -> date | None:
    """Дата голосования из пути записи архива; None для служебных записей."""
    match = ENTRY.match(name)
    if match is None:
        return None
    year, month, day = (int(value) for value in match.groups())
    try:
        return date(year, month, day)
    except ValueError:
        return None


def main() -> int:
    parser = argparse.ArgumentParser(description="Урезать архив голосований по диапазону дат")
    parser.add_argument("--zip", default="vote-master.zip", help="исходный архив")
    parser.add_argument("--from", dest="date_from", default="2021-10-12", help="дата с (включительно), ГГГГ-ММ-ДД")
    parser.add_argument("--to", dest="date_to", default="2099-12-31", help="дата по (включительно), ГГГГ-ММ-ДД")
    parser.add_argument("--out", default="vote-master-cut.zip", help="куда записать результат")
    args = parser.parse_args()

    date_from = date.fromisoformat(args.date_from)
    date_to = date.fromisoformat(args.date_to)
    if date_from > date_to:
        print("Ошибка: --from больше --to", file=sys.stderr)
        return 2

    total = kept = 0
    by_year: dict[int, int] = {}

    with zipfile.ZipFile(args.zip) as source:
        targets = []
        for info in source.infolist():
            voted = entry_date(info.filename)
            if voted is None:
                continue
            total += 1
            if date_from <= voted <= date_to:
                targets.append(info)
                by_year[voted.year] = by_year.get(voted.year, 0) + 1

        if not targets:
            print("В диапазоне нет ни одного голосования", file=sys.stderr)
            return 1

        with zipfile.ZipFile(args.out, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as target:
            for index, info in enumerate(targets, start=1):
                target.writestr(info.filename, source.read(info.filename))
                if index % 1000 == 0:
                    print(f"  {index} из {len(targets)}", file=sys.stderr)

    kept = len(targets)
    print(f"Голосований в исходном архиве: {total}")
    print(f"Отобрано {date_from}..{date_to}: {kept} ({kept / total:.1%})")
    print("По годам: " + ", ".join(f"{year}: {count}" for year, count in sorted(by_year.items())))
    print(f"Записано: {args.out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())