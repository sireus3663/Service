from data_base.core import DBCore
from data_base.CRUD_commands import UserCommands, OrderCommands, CatalogCommands, ReviewCommands

dbCore = DBCore()
from data_base.core import DBCore
from data_base.CRUD_commands import UserCommands, OrderCommands, CatalogCommands, ReviewCommands

dbCore = DBCore()

with dbCore.session() as s:
    uc = UserCommands(s)
    user = uc.create_user("client1", "client1@mail.ru", "hash", "Иван Иванов", "+79990000001")
    device = uc.create_device(user.id, "Ноутбук", "Lenovo", "SN001")
    s.commit()

with dbCore.session() as s:
    uc = UserCommands(s)
    user = uc.get_user_by_login("client1")
    device = uc.get_devices_by_user(user.id)[0]

    oc = OrderCommands(s)
    status = oc.create_status("Новый")
    order = oc.create_order("ORD-001", user.id, device.id, status.id, "Не включается")

    cc = CatalogCommands(s)
    category = cc.create_category("Запчасти", "Комплектующие")
    item = cc.create_catalog_item(
        "Батарея", "part", category.id, "Аккумулятор", 1500, "1 день", "photo.jpg"
    )

    rc = ReviewCommands(s)
    review = rc.create_review(user.id, item.id, 5, "Отлично", order.id)
    s.commit()