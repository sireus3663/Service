def test_categories_crud_and_guards(client, users, base_data):
    a_hdr = users["admin"]["headers"]
    c_hdr = users["client"]["headers"]
    assert client.post("/api/catalog/categories", headers=c_hdr, json={"name": "Тест"}).status_code == 403
    assert client.post("/api/catalog/categories", headers=a_hdr, json={"name": "   "}).status_code == 400
    dup = client.post("/api/catalog/categories", headers=a_hdr, json={"name": "ремонт ноутбуков"})
    assert dup.status_code == 409
    assert client.delete(f"/api/catalog/categories/{base_data['category_id']}", headers=a_hdr).status_code == 400
    created = client.post("/api/catalog/categories", headers=a_hdr, json={"name": "Смартфоны", "description": "Ремонт"})
    assert created.status_code == 201
    cat_id = created.json()["id"]
    upd = client.put(f"/api/catalog/categories/{cat_id}", headers=a_hdr, json={"name": "Телефоны"})
    assert upd.status_code == 200
    assert upd.json()["name"] == "Телефоны"
    assert client.delete(f"/api/catalog/categories/{cat_id}", headers=a_hdr).status_code == 200

def test_catalog_search_filter_and_sort(client, base_data):
    all_items = client.get("/api/catalog")
    assert all_items.status_code == 200
    assert len(all_items.json()) == 2
    by_desc = client.get("/api/catalog", params={"search": "термопасты"})
    assert by_desc.status_code == 200
    assert [i["id"] for i in by_desc.json()] == [base_data["service_id"]]
    parts = client.get("/api/catalog", params={"item_type": "part", "in_stock": True})
    assert parts.status_code == 200
    assert [i["id"] for i in parts.json()] == [base_data["part_id"]]
    desc = client.get("/api/catalog", params={"sort_by": "price_desc"})
    assert [i["price"] for i in desc.json()] == [3500.0, 1500.0]
    exact = client.get("/api/catalog", params={"min_price": 1500, "max_price": 1500})
    assert len(exact.json()) == 1
    assert client.get("/api/catalog", params={"min_price": 5000, "max_price": 1000}).status_code == 400
    assert client.get("/api/catalog", params={"sort_by": "unknown"}).status_code == 400

def test_catalog_item_crud_and_stock(client, users, base_data):
    a_hdr = users["admin"]["headers"]
    bad_type = client.post("/api/catalog", headers=a_hdr, json={
        "name": "Странное",
        "item_type": "other",
        "category_id": base_data["category_id"],
        "price": 100,
    })
    assert bad_type.status_code == 400
    neg_price = client.post("/api/catalog", headers=a_hdr, json={
        "name": "Минус",
        "item_type": "service",
        "category_id": base_data["category_id"],
        "price": -1,
    })
    assert neg_price.status_code == 422
    free_item = client.post("/api/catalog", headers=a_hdr, json={
        "name": "Бесплатная диагностика",
        "item_type": "service",
        "category_id": base_data["category_id"],
        "price": 0,
    })
    assert free_item.status_code == 201
    new_id = free_item.json()["id"]
    assert client.patch(f"/api/catalog/{base_data['service_id']}/stock", headers=a_hdr, json={"stock_qty": 3}).status_code == 400
    ok_stock = client.patch(f"/api/catalog/{base_data['part_id']}/stock", headers=a_hdr, json={"stock_qty": 0})
    assert ok_stock.status_code == 200
    assert ok_stock.json()["stock_qty"] == 0
    assert client.get("/api/catalog/99999").status_code == 404
    assert client.delete(f"/api/catalog/{new_id}", headers=a_hdr).status_code == 200

def test_reviews_and_rating_recalc(client, users, base_data):
    c_hdr = users["client"]["headers"]
    m_hdr = users["master"]["headers"]
    item_id = base_data["service_id"]
    assert client.post(f"/api/catalog/{item_id}/reviews", headers=c_hdr, json={"rating": 0, "review_text": "Нет"}).status_code == 422
    assert client.post(f"/api/catalog/{item_id}/reviews", headers=c_hdr, json={"rating": 6, "review_text": "Много"}).status_code == 422
    assert client.post(f"/api/catalog/{item_id}/reviews", headers=c_hdr, json={"rating": 5, "review_text": "   "}).status_code == 400
    r1 = client.post(f"/api/catalog/{item_id}/reviews", headers=c_hdr, json={
        "rating": 5,
        "review_text": "Отлично почистили",
        "master_id": users["master"]["id"],
    })
    assert r1.status_code == 201
    rev1_id = r1.json()["id"]
    r2 = client.post(f"/api/catalog/{item_id}/reviews", headers=m_hdr, json={
        "rating": 3,
        "review_text": "Нормально",
    })
    assert r2.status_code == 201
    rev2_id = r2.json()["id"]
    item = client.get(f"/api/catalog/{item_id}").json()
    assert item["average_rating"] == 4.0
    assert len(item["reviews"]) == 2
    assert client.put(f"/api/catalog/reviews/{rev1_id}", headers=m_hdr, json={"rating": 1}).status_code == 403
    assert client.delete(f"/api/catalog/reviews/{rev1_id}", headers=c_hdr).status_code == 200
    assert client.delete(f"/api/catalog/reviews/{rev2_id}", headers=m_hdr).status_code == 200
    assert client.get(f"/api/catalog/{item_id}").json()["average_rating"] == 0.0