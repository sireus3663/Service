def test_health(client):
    res = client.get("/api/health")
    assert res.status_code == 200
    assert res.json() == {"status": "ok"}

def test_register_and_me(client):
    res = client.post("/api/auth/register", json={
        "login": "kirill",
        "email": "kirill@test.local",
        "password": "secret",
        "full_name": "Кирилл Тестов",
        "phone": "+79991112233",
    })
    assert res.status_code == 201
    body = res.json()
    assert body["role"] == "client"
    assert body["token"]
    me = client.get("/api/auth/me", headers={"Authorization": f"Bearer {body['token']}"})
    assert me.status_code == 200
    assert me.json()["login"] == "kirill"

def test_register_duplicate_login_and_email(client, users):
    r1 = client.post("/api/auth/register", json={
        "login": "client_user",
        "email": "new@test.local",
        "password": "123",
        "full_name": "Дубль",
    })
    assert r1.status_code == 409
    r2 = client.post("/api/auth/register", json={
        "login": "new_login",
        "email": "client@test.local",
        "password": "123",
        "full_name": "Дубль",
    })
    assert r2.status_code == 409

def test_register_empty_fields(client):
    res = client.post("/api/auth/register", json={
        "login": "   ",
        "email": "empty@test.local",
        "password": "",
        "full_name": "   ",
    })
    assert res.status_code == 400

def test_login_and_auth_errors(client, users):
    ok = client.post("/api/auth/login", json={"login": "client_user", "password": "pass123"})
    assert ok.status_code == 200
    assert ok.json()["token"]
    bad_pwd = client.post("/api/auth/login", json={"login": "client_user", "password": "wrong"})
    assert bad_pwd.status_code == 401
    assert client.get("/api/auth/me").status_code == 401
    assert client.get("/api/auth/me", headers={"Authorization": "Bearer fake-token"}).status_code == 401

def test_logout_invalidates_token(client, users):
    headers = users["client"]["headers"]
    assert client.post("/api/auth/logout", headers=headers).status_code == 200
    assert client.get("/api/auth/me", headers=headers).status_code == 401

def test_change_password(client, users):
    headers = users["client"]["headers"]
    same = client.post("/api/auth/change-password", headers=headers, json={
        "old_password": "pass123",
        "new_password": "pass123",
    })
    assert same.status_code == 400
    empty = client.post("/api/auth/change-password", headers=headers, json={
        "old_password": "pass123",
        "new_password": "   ",
    })
    assert empty.status_code == 400
    ok = client.post("/api/auth/change-password", headers=headers, json={
        "old_password": "pass123",
        "new_password": "newpass456",
    })
    assert ok.status_code == 200
    new_token = ok.json()["token"]
    assert client.get("/api/auth/me", headers=headers).status_code == 401
    assert client.get("/api/auth/me", headers={"Authorization": f"Bearer {new_token}"}).status_code == 200

def test_users_list_admin_only(client, users):
    assert client.get("/api/auth/users", headers=users["client"]["headers"]).status_code == 403
    res = client.get("/api/auth/users", headers=users["admin"]["headers"])
    assert res.status_code == 200
    assert len(res.json()) == 3

def test_devices_crud_and_access(client, users):
    c_hdr = users["client"]["headers"]
    m_hdr = users["master"]["headers"]
    bad = client.post("/api/device", headers=c_hdr, json={
        "device_type": "   ",
        "model": "",
        "serial_number": "SN-EMPTY",
    })
    assert bad.status_code == 400
    created = client.post("/api/device", headers=c_hdr, json={
        "device_type": "Смартфон",
        "model": "iPhone 14",
        "serial_number": "SN-IPH-1",
    })
    assert created.status_code == 201
    dev_id = created.json()["id"]
    my_list = client.get("/api/device", headers=c_hdr)
    assert my_list.status_code == 200
    assert len(my_list.json()) == 1
    assert client.patch(f"/api/device/{dev_id}", headers=m_hdr, json={"model": "X"}).status_code == 403
    assert client.delete(f"/api/device/{dev_id}", headers=m_hdr).status_code == 403
    assert client.patch(f"/api/device/{dev_id}", headers=c_hdr, json={}).status_code == 400
    upd = client.patch(f"/api/device/{dev_id}", headers=c_hdr, json={"model": "iPhone 14 Pro"})
    assert upd.status_code == 200
    assert upd.json()["model"] == "iPhone 14 Pro"
    assert client.delete(f"/api/device/{dev_id}", headers=c_hdr).status_code == 200

def test_delete_device_used_in_order(client, users, base_data):
    c_hdr = users["client"]["headers"]
    order = client.post("/api/orders", headers=c_hdr, json={
        "device_id": base_data["device_id"],
        "malfunction": "Не включается экран",
    })
    assert order.status_code == 201
    res = client.delete(f"/api/device/{base_data['device_id']}", headers=c_hdr)
    assert res.status_code == 400

def test_roles_and_specializations(client, users):
    a_hdr = users["admin"]["headers"]
    c_hdr = users["client"]["headers"]
    assert client.post("/api/role/specializations", headers=c_hdr, json={"name": "Пайка"}).status_code == 403
    sp = client.post("/api/role/specializations", headers=a_hdr, json={"name": "Ноутбуки"})
    assert sp.status_code == 201
    sp_id = sp.json()["id"]
    assert client.post("/api/role/specializations", headers=a_hdr, json={"name": "Ноутбуки"}).status_code == 409
    uid = users["client"]["id"]
    prom = client.post("/api/role/masters", headers=a_hdr, json={"user_id": uid})
    assert prom.status_code == 201
    assert prom.json()["role"] == "master"
    assert client.post("/api/role/masters", headers=a_hdr, json={"user_id": uid}).status_code == 409
    bind = client.post(f"/api/role/masters/{uid}/specializations", headers=a_hdr, json={"specialization_id": sp_id})
    assert bind.status_code == 201
    assert len(bind.json()) == 1
    assert client.delete(f"/api/role/masters/{uid}", headers=a_hdr).status_code == 200
    assert client.get(f"/api/role/masters/{uid}").status_code == 404