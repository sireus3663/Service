import re
from datetime import datetime
from pathlib import Path
import openpyxl
from data_base.CRUD_commands import CatalogCommands, OrderCommands, PhotoCommands, ReviewCommands, UserCommands
from logger import log_info, log_warning
from storage import delete_photo_file, save_upload

ROLE_MAP = {
    "авторизованный клиент": "client",
    "клиент": "client",
    "мастер/менеджер": "master",
    "мастер": "master",
    "администратор": "admin",
}

TYPE_MAP = {
    "услуга": "service",
    "запчасть": "part",
}


def _parse_dt(value):
    if isinstance(value, datetime):
        return value
    text = str(value or "").strip()
    for fmt in ("%Y-%m-%d %H:%M", "%Y-%m-%d"):
        try:
            return datetime.strptime(text, fmt)
        except ValueError:
            pass
    return datetime.now()


def _extract_login(text):
    raw = str(text or "").strip()
    if not raw:
        return None
    return raw.split(" ", 1)[0].strip()


def _parse_devices(raw):
    devices = []
    if not raw:
        return devices
    for part in str(raw).split(";"):
        chunk = part.strip()
        if not chunk:
            continue
        m = re.match(r"^([^-]+?)\s*-\s*(.+?)\s*\(SN:\s*([^)]+)\)$", chunk)
        if m:
            devices.append((m.group(1).strip(), m.group(2).strip(), m.group(3).strip()))
    return devices


def _rows(import_dir: Path, filename: str):
    path = import_dir / filename
    wb = openpyxl.load_workbook(path, data_only=True)
    ws = wb.active
    return list(ws.iter_rows(min_row=2, values_only=True))


def _parse_photo_filename(url) -> str | None:
    raw = str(url or "").strip()
    if not raw:
        return None
    path = raw.split("?", 1)[0].split("#", 1)[0]
    if path.endswith("/"):
        return None
    name = re.split(r"[/\\]", path)[-1].strip()
    return name or None


def _import_photo(import_dir: Path, item, photo_url, pc: PhotoCommands, stats):
    filename = _parse_photo_filename(photo_url)
    if filename is None:
        return
    source = import_dir / "photos" / filename
    if not source.is_file():
        log_warning("Import", f"Фото {filename} для позиции {item.name} не найдено в {source.parent}")
        return
    try:
        with open(source, "rb") as file_obj:
            _, stored_path = save_upload(file_obj)
    except Exception as exc:
        log_warning("Import", f"Не удалось импортировать фото {filename} для позиции {item.name}: {exc}")
        return
    try:
        photo = pc.create_photo(
            catalog_item_id=item.id,
            file_path=stored_path,
            endpoint_path="",
        )
        photo.endpoint_path = f"/api/catalog/photo/{photo.id}"
    except BaseException:
        delete_photo_file(stored_path)
        raise
    stats["photos"] += 1


def import_all(db_core, import_way):
    import_dir = Path(import_way)
    if not import_dir.is_dir():
        raise FileNotFoundError(f"Папка импорта не найдена: {import_dir}")

    stats = {"users": 0, "devices": 0, "categories": 0, "items": 0, "photos": 0, "orders": 0, "reviews": 0}

    db_core.create_admin()

    with db_core.session() as s:
        uc = UserCommands(s)
        cc = CatalogCommands(s)
        oc = OrderCommands(s)
        rc = ReviewCommands(s)
        pc = PhotoCommands(s)

        # 1) пользователи, специализации и устройства
        spec_cache = {sp.name: sp for sp in uc.get_specializations()}
        device_by_sn = {}
        for row in _rows(import_dir, "Service_Users_import.xlsx"):
            if not row or not row[0]:
                continue
            login, email, pwd_hash, full_name, phone, role_ru, reg_date, spec_name, devices_raw = row[:9]
            user = uc.get_user_by_login(str(login).strip())
            if user is None:
                role = ROLE_MAP.get(str(role_ru or "").strip().lower(), "client")
                user = uc.create_user(
                    login=str(login).strip(),
                    email=str(email).strip(),
                    password_hash=str(pwd_hash or ""),
                    full_name=str(full_name).strip(),
                    phone=str(phone or "").strip(),
                    role=role,
                )
                user.created_at = _parse_dt(reg_date)
                stats["users"] += 1

            if spec_name:
                sp_text = str(spec_name).strip()
                sp = spec_cache.get(sp_text)
                if sp is None:
                    sp = uc.create_specialization(sp_text)
                    spec_cache[sp_text] = sp
                if uc.get_master_specialization(user.id, sp.id) is None:
                    uc.add_master_specialization(user.id, sp.id)

            existing_sns = {d.serial_number: d for d in uc.get_devices_by_user(user.id)}
            device_by_sn.update(existing_sns)
            for dtype, model, sn in _parse_devices(devices_raw):
                if sn not in existing_sns:
                    dev = uc.create_device(user.id, dtype, model, sn)
                    existing_sns[sn] = dev
                    device_by_sn[sn] = dev
                    stats["devices"] += 1

        # 2) категории и каталог
        sku_to_item = {}
        existing_items = {i.name: i for i in cc.get_catalog_items()}
        for row in _rows(import_dir, "Service_Catalog_import.xlsx"):
            if not row or not row[0]:
                continue
            sku, item_type_ru, name, cat_name, cat_desc, desc, price, lead_time, stock_qty, _compat, photo_url, rating = row[:12]
            cat = cc.get_category_by_name(str(cat_name).strip())
            if cat is None:
                cat = cc.create_category(str(cat_name).strip(), str(cat_desc or "").strip())
                stats["categories"] += 1

            item_name = str(name).strip()
            item = existing_items.get(item_name)
            if item is None:
                item_type = TYPE_MAP.get(str(item_type_ru or "").strip().lower(), "service")
                item = cc.create_catalog_item(
                    name=item_name,
                    item_type=item_type,
                    category_id=cat.id,
                    description=str(desc or "").strip(),
                    price=float(price or 0),
                    lead_time=str(lead_time or "").strip(),
                    average_rating=float(rating or 0),
                    stock_qty=int(stock_qty) if stock_qty is not None else 0,
                )
                existing_items[item_name] = item
                stats["items"] += 1
                _import_photo(import_dir, item, photo_url, pc, stats)
            sku_to_item[str(sku).strip()] = item

        # 3) статусы и заявки
        status_order = [
            "Новая заявка",
            "Создана клиентом онлайн",
            "Принят в ремонт",
            "Диагностика завершена",
            "В работе",
            "Готов к выдаче",
            "Выдан клиенту",
        ]
        for idx, st_name in enumerate(status_order, start=1):
            if oc.get_status_by_name(st_name) is None:
                oc.create_status(st_name, idx)

        def _get_or_create_status(name_str: str):
            clean = name_str.strip()
            st = oc.get_status_by_name(clean)
            if st is None:
                st = oc.create_status(clean, len(oc.get_statuses()) + 1)
            return st

        orders_by_num = {o.order_number: o for o in oc.get_orders()}
        for row in _rows(import_dir, "Service_Orders_import.xlsx"):
            if not row or not row[0]:
                continue
            (
                order_num, client_raw, _phone, dev_raw, malfunction,
                master_raw, cur_status_raw, history_raw, services_raw,
                parts_raw, _total, created_raw,
            ) = row[:12]
            order_num = str(order_num).strip()
            if order_num in orders_by_num:
                continue

            client = uc.get_user_by_login(_extract_login(client_raw))
            master_login = _extract_login(master_raw)
            master = uc.get_user_by_login(master_login) if master_login else None
            if client is None:
                continue

            dev_parts = [p.strip() for p in str(dev_raw or "").split("/")]
            sn = dev_parts[2] if len(dev_parts) >= 3 else ""
            device = device_by_sn.get(sn)
            if device is None and len(dev_parts) >= 3:
                device = uc.create_device(client.id, dev_parts[0], dev_parts[1], sn)
                device_by_sn[sn] = device
                stats["devices"] += 1
            if device is None:
                continue

            cur_status = _get_or_create_status(str(cur_status_raw or "Новая заявка"))
            order = oc.create_order(
                order_number=order_num,
                user_id=client.id,
                device_id=device.id,
                status_id=cur_status.id,
                malfunction=str(malfunction or "").strip(),
                master_id=master.id if master else None,
            )
            order.created_at = _parse_dt(created_raw)
            orders_by_num[order_num] = order
            stats["orders"] += 1

            # история статусов
            for chunk in str(history_raw or "").split(";"):
                chunk = chunk.strip()
                if not chunk:
                    continue
                m = re.match(r"^(\d{4}-\d{2}-\d{2}\s+\d{2}:\d{2}):\s*(.+)$", chunk)
                if m:
                    st = _get_or_create_status(m.group(2))
                    h = oc.add_status_history(order.id, st.id)
                    h.changed_at = _parse_dt(m.group(1))

            # услуги
            for chunk in str(services_raw or "").split(";"):
                chunk = chunk.strip()
                if not chunk:
                    continue
                parts = [p.strip() for p in chunk.split(" - ")]
                item = sku_to_item.get(parts[0])
                if item is not None:
                    price = float(parts[-1]) if parts[-1].replace(".", "", 1).isdigit() else float(item.price)
                    oc.create_order_item(order.id, item.id, 1, price)

            # запчасти
            for chunk in str(parts_raw or "").split(";"):
                chunk = chunk.strip()
                if not chunk:
                    continue
                parts = [p.strip() for p in chunk.split(" - ")]
                item = sku_to_item.get(parts[0])
                if item is not None:
                    qty = int(parts[-2]) if len(parts) >= 4 and parts[-2].isdigit() else 1
                    price = float(parts[-1]) if parts[-1].replace(".", "", 1).isdigit() else float(item.price)
                    oc.create_order_item(order.id, item.id, qty, price)

        # 4) отзывы
        existing_reviews = {(r.user_id, r.catalog_item_id, r.review_text) for r in rc.get_reviews()}
        for row in _rows(import_dir, "Service_Reviews_import.xlsx"):
            if not row or not row[0]:
                continue
            _rid, order_num, item_raw, _cat, master_login, client_login, _fio, rating, text, rev_date = row[:10]
            client = uc.get_user_by_login(str(client_login or "").strip())
            sku = str(item_raw or "").split(":", 1)[0].strip()
            item = sku_to_item.get(sku)
            if client is None or item is None:
                continue
            key = (client.id, item.id, str(text or "").strip())
            if key in existing_reviews:
                continue
            order = orders_by_num.get(str(order_num or "").strip())
            master = uc.get_user_by_login(str(master_login or "").strip()) if master_login else None
            rev = rc.create_review(
                user_id=client.id,
                catalog_item_id=item.id,
                rating=int(rating),
                review_text=str(text or "").strip(),
                order_id=order.id if order else None,
                master_id=master.id if master else None,
            )
            rev.created_at = _parse_dt(rev_date)
            existing_reviews.add(key)
            stats["reviews"] += 1

        s.commit()

    log_info("Import", f"Автоимпорт завершен: {stats}")
    return stats
