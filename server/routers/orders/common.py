from datetime import datetime

from data_base.models import Order

SERVICE_TYPES = ["service", "услуга"]
PART_TYPES = ["part", "запчасть", "запчасти"]


def order_total(order):
    total = 0
    for item in order.items:
        total += float(item.price_at_order) * item.quantity
    return round(total, 2)


def order_summary(order):
    client_name = ""
    if order.client is not None:
        client_name = order.client.full_name

    device_type = ""
    device_model = ""
    serial_number = ""
    if order.device is not None:
        device_type = order.device.device_type
        device_model = order.device.model
        serial_number = order.device.serial_number

    master_name = ""
    if order.master is not None:
        master_name = order.master.full_name

    status_name = ""
    if order.status is not None:
        status_name = order.status.name

    return {
        "id": order.id,
        "order_number": order.order_number,
        "user_id": order.user_id,
        "client_name": client_name,
        "device_id": order.device_id,
        "device_type": device_type,
        "device_model": device_model,
        "serial_number": serial_number,
        "master_id": order.master_id,
        "master_name": master_name,
        "status_id": order.status_id,
        "status_name": status_name,
        "malfunction": order.malfunction,
        "created_at": order.created_at,
        "total_cost": order_total(order),
    }


def order_details(order):
    data = order_summary(order)
    items = []
    for item in order.items:
        name = ""
        item_type = ""
        if item.catalog_item is not None:
            name = item.catalog_item.name
            item_type = item.catalog_item.item_type

        items.append({
            "id": item.id,
            "catalog_item_id": item.catalog_item_id,
            "name": name,
            "item_type": item_type,
            "quantity": item.quantity,
            "price_at_order": float(item.price_at_order),
            "sum": round(float(item.price_at_order) * item.quantity, 2),
        })

    data["items"] = items
    return data


def history_list(history):
    result = []
    for row in history:
        status_name = ""
        if row.status is not None:
            status_name = row.status.name

        result.append({
            "status_id": row.status_id,
            "status_name": status_name,
            "changed_at": row.changed_at,
        })
    return result


def next_order_number(session):
    prefix = f"REQ-{datetime.now().year}-"
    max_suffix = 0
    orders = session.query(Order).all()

    for order in orders:
        number = order.order_number
        if number is None or not number.startswith(prefix):
            continue
        suffix = number[len(prefix):]
        if suffix.isdigit():
            value = int(suffix)
            if value > max_suffix:
                max_suffix = value

    return f"{prefix}{max_suffix + 1:03d}"
