from fastapi import APIRouter, File, Header, HTTPException, UploadFile
from fastapi.responses import FileResponse

from auth_helper import require_roles
from data_base.CRUD_commands import CatalogCommands, PhotoCommands
from db import get_session
from logger import log_info
from routers.catalog.common import photo_dict
from storage import delete_photo_file, media_type_for_path, resolve_photo_path, save_upload

router = APIRouter(tags=["Catalog"])


def _find_photo(session, item_id: int, photo_id: int):
    item = CatalogCommands(session).get_catalog_item(item_id)
    if item is None:
        raise HTTPException(status_code=404, detail="Позиция каталога не найдена")
    photo = PhotoCommands(session).get_photo(photo_id)
    if photo is None or photo.catalog_item_id != item_id:
        raise HTTPException(status_code=404, detail="Фото не найдено")
    return photo


@router.get("/catalog/{item_id}/photos")
def list_catalog_photos(item_id: int):
    with get_session() as s:
        item = CatalogCommands(s).get_catalog_item(item_id)
        if item is None:
            raise HTTPException(status_code=404, detail="Позиция каталога не найдена")
        photos = PhotoCommands(s).get_photos_by_item(item_id)
        return [photo_dict(p) for p in photos]


@router.get("/catalog/photo/{photo_id}")
def get_catalog_photo(photo_id: int):
    with get_session() as s:
        photo = PhotoCommands(s).get_photo(photo_id)
        if photo is None:
            raise HTTPException(status_code=404, detail="Фото не найдено")
        path = resolve_photo_path(photo.file_path)
        if not path.is_file():
            raise HTTPException(status_code=404, detail="Файл фото не найден")
        return FileResponse(path, media_type=media_type_for_path(path))


@router.post("/catalog/{item_id}/photos", status_code=201)
def upload_catalog_photo(
    item_id: int,
    file: UploadFile = File(...),
    authorization: str | None = Header(default=None),
):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        item = CatalogCommands(s).get_catalog_item(item_id)
        if item is None:
            raise HTTPException(status_code=404, detail="Позиция каталога не найдена")
        _, stored_path = save_upload(file.file)
        try:
            pc = PhotoCommands(s)
            photo = pc.create_photo(
                catalog_item_id=item_id,
                file_path=stored_path,
                endpoint_path="",
            )
            photo.endpoint_path = f"/api/catalog/photo/{photo.id}"
            s.commit()
        except BaseException:
            s.rollback()
            delete_photo_file(stored_path)
            raise
        log_info("Photos", f"Администратор {admin.login} загрузил фото {photo.id} для позиции {item_id}")
        return photo_dict(photo)


@router.delete("/catalog/{item_id}/photos/{photo_id}")
def delete_catalog_photo(
    item_id: int,
    photo_id: int,
    authorization: str | None = Header(default=None),
):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        photo = _find_photo(s, item_id, photo_id)
        file_path = photo.file_path
        PhotoCommands(s).delete_photo(photo)
        s.commit()
        delete_photo_file(file_path)
        log_info("Photos", f"Администратор {admin.login} удалил фото {photo_id} позиции {item_id}")
        return {"message": f"Фото {photo_id} удалено"}
