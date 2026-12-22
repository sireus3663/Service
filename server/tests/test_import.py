from pathlib import Path
import pytest
from data_base.import_excel import _extract_login, _parse_devices, import_all
IMPORTS_DIR = Path(__file__).resolve().parent.parent.parent / "imports"

def test_import_parse_helpers():
    assert _extract_login("ivanov (Иван Иванов)") == "ivanov"
    assert _extract_login("   ") is None
    devs = _parse_devices("Ноутбук - Lenovo IdeaPad (SN: SN123); Смартфон - iPhone 13 (SN: SN456)")
    assert devs == [
        ("Ноутбук", "Lenovo IdeaPad", "SN123"),
        ("Смартфон", "iPhone 13", "SN456"),
    ]
    assert _parse_devices("") == []

def test_import_excel_real_files(test_db):
    stats = import_all(test_db, str(IMPORTS_DIR))
    assert stats["users"] > 0
    assert stats["categories"] > 0
    assert stats["items"] > 0
    assert stats["orders"] > 0
    assert stats["reviews"] > 0
    second = import_all(test_db, str(IMPORTS_DIR))
    assert second == {"users": 0, "devices": 0, "categories": 0, "items": 0, "orders": 0, "reviews": 0}

def test_import_missing_folder(test_db):
    with pytest.raises(FileNotFoundError):
        import_all(test_db, "C:/nonexistent_import_folder_12345")