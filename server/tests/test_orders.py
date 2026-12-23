from datetime import datetime

def test_create_order_and_guest_track(client, users, base_data):
    c_hdr = users["client"]["headers"]
    m_hdr = users["master"]["headers"]
    bad = client.post("/api/orders", headers=c_hdr, json={
        "device_id": base_data["device_id"],
        "malfunction": "   ",
    })
    assert bad.status_code == 400
    alien = client.post("/api/orders", headers=m_hdr, json={
        "device_id": base_data["device_id"],
        "malfunction": "Чужое",
    })
    assert alien.status_code == 403
    res = client.post("/api/orders", headers=c_hdr, json={
        "device_id": base_data["device_id"],
        "malfunction": "Греется и шумит",
    })
    assert res.status_code == 201
    order = res.json()
    assert order["order_number"] == f"REQ-{datetime.now().year}-001"
    assert order["status_id"] == base_data["status_new_id"]
    track = client.get(f"/api/orders/track/{order['order_number']}")
    assert track.status_code == 200
    assert len(track.json()["history"]) == 1
    assert client.get("/api/orders/track/REQ-0000-999").status_code == 404

def test_orders_access_and_filters(client, users, base_data):
    c_hdr = users["client"]["headers"]
    m_hdr = users["master"]["headers"]
    created = client.post("/api/orders", headers=c_hdr, json={
        "device_id": base_data["device_id"],
        "malfunction": "Разбит экран",
    }).json()
    assert len(client.get("/api/me/orders", headers=c_hdr).json()) == 1
    assert client.get("/api/orders", headers=c_hdr).status_code == 403
    found = client.get("/api/orders", headers=m_hdr, params={"search": "экран"})
    assert found.status_code == 200
    assert [o["id"] for o in found.json()] == [created["id"]]
    assert client.get("/api/orders", headers=m_hdr, params={"sort_by": "bad"}).status_code == 400
    reg = client.post("/api/auth/register", json={
        "login": "client2",
        "email": "client2@test.local",
        "password": "123",
        "full_name": "Второй Клиент",
    }).json()
    c2_hdr = {"Authorization": f"Bearer {reg['token']}"}
    assert client.get(f"/api/orders/{created['id']}", headers=c2_hdr).status_code == 403

def test_order_status_update_and_history(client, users, base_data):
    c_hdr = users["client"]["headers"]
    m_hdr = users["master"]["headers"]
    oid = client.post("/api/orders", headers=c_hdr, json={
        "device_id": base_data["device_id"],
        "malfunction": "Не заряжается",
    }).json()["id"]
    assert client.patch(f"/api/orders/{oid}/status", headers=c_hdr, json={
        "status_id": base_data["status_work_id"],
    }).status_code == 403
    assert client.patch(f"/api/orders/{oid}/status", headers=m_hdr, json={
        "status_id": base_data["status_work_id"],
        "master_id": users["client"]["id"],
    }).status_code == 400
    upd = client.patch(f"/api/orders/{oid}/status", headers=m_hdr, json={
        "status_id": base_data["status_work_id"],
        "master_id": users["master"]["id"],
    })
    assert upd.status_code == 200
    assert upd.json()["master_id"] == users["master"]["id"]
    client.patch(f"/api/orders/{oid}/status", headers=m_hdr, json={"status_id": base_data["status_work_id"]})
    details = client.get(f"/api/orders/{oid}", headers=m_hdr).json()
    assert len(details["history"]) == 2

def test_order_items_stock_and_total(client, users, base_data):
    c_hdr = users["client"]["headers"]
    m_hdr = users["master"]["headers"]
    oid = client.post("/api/orders", headers=c_hdr, json={
        "device_id": base_data["device_id"],
        "malfunction": "Замена батареи",
    }).json()["id"]
    assert client.post(f"/api/orders/{oid}/services", headers=m_hdr, json={
        "catalog_item_id": base_data["part_id"],
        "quantity": 1,
    }).status_code == 400
    assert client.post(f"/api/orders/{oid}/parts", headers=m_hdr, json={
        "catalog_item_id": base_data["part_id"],
        "quantity": 0,
    }).status_code == 422
    r_srv = client.post(f"/api/orders/{oid}/services", headers=m_hdr, json={
        "catalog_item_id": base_data["service_id"],
        "quantity": 1,
    })
    assert r_srv.status_code == 201
    r_part = client.post(f"/api/orders/{oid}/parts", headers=m_hdr, json={
        "catalog_item_id": base_data["part_id"],
        "quantity": 2,
    })
    assert r_part.status_code == 201
    assert r_part.json()["total_cost"] == 8500.0
    assert client.get(f"/api/catalog/{base_data['part_id']}").json()["stock_qty"] == 3
    over = client.post(f"/api/orders/{oid}/parts", headers=m_hdr, json={
        "catalog_item_id": base_data["part_id"],
        "quantity": 4,
    })
    assert over.status_code == 400
    part_item_id = [i["id"] for i in r_part.json()["items"] if i["catalog_item_id"] == base_data["part_id"]][0]
    after_del = client.delete(f"/api/orders/{oid}/items/{part_item_id}", headers=m_hdr)
    assert after_del.status_code == 200
    assert after_del.json()["total_cost"] == 1500.0
    assert client.get(f"/api/catalog/{base_data['part_id']}").json()["stock_qty"] == 5

def test_delete_order_restores_stock_and_clears_review(client, users, base_data):
    c_hdr = users["client"]["headers"]
    m_hdr = users["master"]["headers"]
    a_hdr = users["admin"]["headers"]
    oid = client.post("/api/orders", headers=c_hdr, json={
        "device_id": base_data["device_id"],
        "malfunction": "Ремонт",
    }).json()["id"]
    client.post(f"/api/orders/{oid}/parts", headers=m_hdr, json={
        "catalog_item_id": base_data["part_id"],
        "quantity": 3,
    })
    rev = client.post(f"/api/catalog/{base_data['part_id']}/reviews", headers=c_hdr, json={
        "rating": 5,
        "review_text": "Хорошая батарея",
        "order_id": oid,
    })
    assert rev.status_code == 201
    assert client.delete(f"/api/orders/{oid}", headers=m_hdr).status_code == 403
    assert client.delete(f"/api/orders/{oid}", headers=a_hdr).status_code == 200
    assert client.get(f"/api/catalog/{base_data['part_id']}").json()["stock_qty"] == 5
    reviews = client.get(f"/api/catalog/{base_data['part_id']}/reviews").json()
    assert len(reviews) == 1
    assert reviews[0]["order_id"] is None

def test_statuses_crud_and_delete_guard(client, users, base_data):
    a_hdr = users["admin"]["headers"]
    c_hdr = users["client"]["headers"]
    client.post("/api/orders", headers=c_hdr, json={
        "device_id": base_data["device_id"],
        "malfunction": "Проверка статуса",
    })
    assert client.post("/api/orders/statuses", headers=a_hdr, json={"name": "Новая заявка"}).status_code == 409
    assert client.delete(f"/api/orders/statuses/{base_data['status_new_id']}", headers=a_hdr).status_code == 400
    st = client.post("/api/orders/statuses", headers=a_hdr, json={"name": "Готов к выдаче", "sort_order": 5})
    assert st.status_code == 201
    st_id = st.json()["id"]
    assert client.delete(f"/api/orders/statuses/{st_id}", headers=a_hdr).status_code == 200