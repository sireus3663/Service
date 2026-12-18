import requests

BASE = "http://127.0.0.1:8000/api/auth"
login = "client1"
email = "client1@mail.ru"
password = "pass12345"
new_password = "newpass12345"

# r = requests.post(f"{BASE}/register", json={
#     "login": login, "email": email, "password": password,
#     "full_name": "Test User", "phone": "+79990000000",
# })
# print("register:", r.status_code, r.text)
# token = r.json()["token"]

# r = requests.post(f"{BASE}/login", json={"login": login, "password": password})
# print("login:", r.status_code, r.text)
# token = r.json()["token"]

# r = requests.post(f"{BASE}/logout", headers={"Authorization": f"Bearer {token}"})
# print("logout:", r.status_code, r.text)

# r = requests.post(f"{BASE}/login", json={"login": login, "password": password})
# token = r.json()["token"]

# r = requests.post(f"{BASE}/terminate-all-sessions", headers={"Authorization": f"Bearer {token}"}, json={
#     "password": password,
# })
# print("terminate-all-sessions:", r.status_code, r.text)

# r = requests.post(f"{BASE}/login", json={"login": login, "password": password})
# token = r.json()["token"]

# r = requests.post(f"{BASE}/change-password", headers={"Authorization": f"Bearer {token}"}, json={
#     "old_password": password, "new_password": new_password,
# })
# print("change-password:", r.status_code, r.text)

token = "lksdfhkl;sdfhkl;hkl2;1hlk;123	4hkl;123hkl;aslhk"
r = requests.get("http://127.0.0.1:8000/api/device",
    headers={"Authorization": f"Bearer {token}"})
print(r.text)
