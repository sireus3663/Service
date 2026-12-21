import uuid
from pathlib import Path

from fastapi import HTTPException

from logger import log_warning

SERVER_DIR = Path(__file__).resolve().parent
DEFAULT_PHOTO_DIR = SERVER_DIR / "uploads" / "catalog"
DEFAULT_MAX_PHOTO_MB = 5
CHUNK_SIZE = 1024 * 1024

MEDIA_TYPES = {
    ".jpg": "image/jpeg",
    ".jpeg": "image/jpeg",
    ".png": "image/png",
    ".webp": "image/webp",
    ".avif": "image/avif",
}


def _read_photo_config() -> tuple[str | None, int]:
    photos_way = None
    max_mb = DEFAULT_MAX_PHOTO_MB
    config_path = SERVER_DIR / "config.txt"
    try:
        with open(config_path, "r", encoding="utf-8") as file:
            for line in file:
                line = line.strip()
                if line.startswith("photos_way="):
                    photos_way = line.split("=", 1)[1].strip() or None
                elif line.startswith("max_photo_mb="):
                    value = line.split("=", 1)[1].strip()
                    if value:
                        try:
                            max_mb = max(1, int(value))
                        except ValueError:
                            pass
    except FileNotFoundError:
        pass
    return photos_way, max_mb


def get_photo_dir() -> Path:
    photos_way, _ = _read_photo_config()
    if photos_way:
        path = Path(photos_way)
        if not path.is_absolute():
            path = SERVER_DIR / path
    else:
        path = DEFAULT_PHOTO_DIR
    path.mkdir(parents=True, exist_ok=True)
    return path


def get_max_photo_bytes() -> int:
    _, max_mb = _read_photo_config()
    return max_mb * 1024 * 1024


def _to_stored_path(path: Path) -> str:
    try:
        return path.relative_to(SERVER_DIR).as_posix()
    except ValueError:
        return str(path)


def resolve_photo_path(file_path: str) -> Path:
    path = Path(file_path)
    if path.is_absolute():
        return path
    return SERVER_DIR / path


def detect_image_type(header: bytes) -> tuple[str, str] | None:
    if header.startswith(b"\xff\xd8\xff"):
        return "image/jpeg", ".jpg"
    if header.startswith(b"\x89PNG\r\n\x1a\n"):
        return "image/png", ".png"
    if len(header) >= 12 and header[:4] == b"RIFF" and header[8:12] == b"WEBP":
        return "image/webp", ".webp"
    if len(header) >= 12 and header[4:8] == b"ftyp" and header[8:12] in (b"avif", b"avis"):
        return "image/avif", ".avif"
    return None


def media_type_for_path(path: Path) -> str:
    return MEDIA_TYPES.get(path.suffix.lower(), "application/octet-stream")


def save_upload(file_obj) -> tuple[str, str]:
    max_bytes = get_max_photo_bytes()
    header = file_obj.read(16)
    if not header:
        raise HTTPException(status_code=400, detail="Файл пустой")
    detected = detect_image_type(header)
    if detected is None:
        raise HTTPException(status_code=400, detail="Поддерживаются только изображения JPEG, PNG, WebP и AVIF")
    media_type, ext = detected

    photo_dir = get_photo_dir()
    dest = photo_dir / f"{uuid.uuid4().hex}{ext}"
    total = 0
    try:
        with open(dest, "wb") as out:
            data = header
            while data:
                total += len(data)
                if total > max_bytes:
                    raise HTTPException(
                        status_code=413,
                        detail=f"Файл слишком большой. Максимум {max_bytes // (1024 * 1024)} МБ",
                    )
                out.write(data)
                data = file_obj.read(CHUNK_SIZE)
    except BaseException:
        try:
            if dest.exists():
                dest.unlink()
        except OSError:
            pass
        raise
    return media_type, _to_stored_path(dest)


def delete_photo_file(file_path: str) -> bool:
    path = resolve_photo_path(file_path)
    try:
        if path.is_file():
            path.unlink()
            return True
    except OSError as exc:
        log_warning("Photos", f"Не удалось удалить файл {path}: {exc}")
    return False
