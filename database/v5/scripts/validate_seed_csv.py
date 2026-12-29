#!/usr/bin/env python3
"""
Reusable pre-import CSV validator for NRP v5.0 bulk seeds (books, institutions, administrations).

Checks:
  - Required columns present & non-empty
  - ISBN-10 / ISBN-13 checksum validation (for books)
  - Numeric ranges (published_year 1000..2200, page_count > 0)
  - Duplicate code / ISBN / normalized name detection

Usage:
  python validate_seed_csv.py books path/to/books.csv
  python validate_seed_csv.py institutions path/to/institutions.csv
  python validate_seed_csv.py administrations path/to/administrations.csv
"""
import csv
import re
import sys
from collections import Counter


def normalize_name(value: str) -> str:
    return re.sub(r"[^a-z0-9\u0600-\u06ff]+", " ", value.lower()).strip()


def is_valid_isbn(raw: str) -> bool:
    digits = re.sub(r"[\s\-]", "", raw).upper()
    if len(digits) == 10 and re.match(r"^\d{9}[\dX]$", digits):
        total = sum((10 - i) * (10 if ch == "X" else int(ch)) for i, ch in enumerate(digits))
        return total % 11 == 0
    if len(digits) == 13 and digits.isdigit():
        total = sum(int(ch) * (1 if i % 2 == 0 else 3) for i, ch in enumerate(digits))
        return total % 10 == 0
    return False


def validate(kind: str, path: str) -> int:
    required = {
        "books": ["title", "author_name", "language", "page_count"],
        "institutions": ["governorate_code", "institution_type_code", "code", "name"],
        "administrations": ["governorate_code", "code", "name"],
    }
    if kind not in required:
        print(f"Unknown dataset kind '{kind}'. Expected one of: {', '.join(required)}")
        return 2

    errors = []
    seen_codes = Counter()
    seen_isbns = Counter()
    seen_names = Counter()

    with open(path, "r", encoding="utf-8-sig", newline="") as f:
        reader = csv.DictReader(f)
        missing_cols = [c for c in required[kind] if c not in (reader.fieldnames or [])]
        if missing_cols:
            print(f"FAIL: missing required columns: {missing_cols}")
            return 1

        row_count = 0
        for idx, row in enumerate(reader, start=2):
            row_count += 1
            for col in required[kind]:
                if not (row.get(col) or "").strip():
                    errors.append(f"Row {idx}: empty required field '{col}'")

            if kind == "books":
                isbn = (row.get("isbn") or "").strip()
                if isbn:
                    if not is_valid_isbn(isbn):
                        errors.append(f"Row {idx}: invalid ISBN checksum '{isbn}'")
                    seen_isbns[re.sub(r"[\s\-]", "", isbn).upper()] += 1
                year = (row.get("published_year") or "").strip()
                if year and not (year.lstrip("-").isdigit() and -1000 <= int(year) <= 2200):
                    errors.append(f"Row {idx}: invalid published_year '{year}'")
                pages = (row.get("page_count") or "").strip()
                if pages and not (pages.isdigit() and int(pages) > 0):
                    errors.append(f"Row {idx}: page_count must be > 0, got '{pages}'")
                seen_names[normalize_name(row.get("title", ""))] += 1
            else:
                seen_codes[(row.get("code") or "").strip()] += 1
                seen_names[normalize_name(row.get("name", ""))] += 1

    dupes_code = [k for k, v in seen_codes.items() if k and v > 1]
    dupes_isbn = [k for k, v in seen_isbns.items() if k and v > 1]
    dupes_name = [k for k, v in seen_names.items() if k and v > 1]
    for d in dupes_code:
        errors.append(f"Duplicate code: '{d}'")
    for d in dupes_isbn:
        errors.append(f"Duplicate ISBN: '{d}'")

    print(f"Validated {row_count} {kind} rows from {path}")
    if dupes_name:
        print(f"Warnings (duplicate normalized names to review manually): {dupes_name[:10]}")
    if errors:
        print(f"FAIL: {len(errors)} error(s):")
        for e in errors[:25]:
            print("  -", e)
        return 1
    print("PASS: 0 validation errors.")
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 3:
        print("Usage: python validate_seed_csv.py <books|institutions|administrations> <csv_path>")
        sys.exit(2)
    sys.exit(validate(sys.argv[1], sys.argv[2]))
