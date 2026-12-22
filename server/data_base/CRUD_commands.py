from data_base.models import Token, User, Device, Specialization, MasterSpecialization, Order, OrderItem, OrderStatusHistory, Status, Category, CatalogItem, CatalogPhoto, Review


class UserCommands:
    def __init__(self, db):
        self.db = db

    def create_user(self, login, email, password_hash, full_name, phone, role="client"):
        user = User(login=login, email=email, password_hash=password_hash,
                    full_name=full_name, phone=phone, role=role)
        self.db.add(user)
        self.db.flush()
        return user

    def get_user(self, user_id):
        return self.db.get(User, user_id)

    def get_user_by_login(self, login):
        return self.db.query(User).filter(User.login == login).first()
    
    def get_user_by_email(self, email):
        return self.db.query(User).filter(User.email == email).first()

    def get_users(self):
        return self.db.query(User).all()

    def update_user(self, user, **fields):
        for key, value in fields.items():
            setattr(user, key, value)
        self.db.flush()
        return user

    def delete_user(self, user):
        self.db.delete(user)

    def create_device(self, user_id, device_type, model, serial_number):
        device = Device(user_id=user_id, device_type=device_type,
                        model=model, serial_number=serial_number)
        self.db.add(device)
        self.db.flush()
        return device

    def get_device(self, device_id):
        return self.db.get(Device, device_id)

    def get_devices_by_user(self, user_id):
        return self.db.query(Device).filter(Device.user_id == user_id).all()

    def update_device(self, device, **fields):
        for key, value in fields.items():
            setattr(device, key, value)
        self.db.flush()
        return device

    def delete_device(self, device):
        self.db.delete(device)

    def create_specialization(self, name):
        specialization = Specialization(name=name)
        self.db.add(specialization)
        self.db.flush()
        return specialization

    def get_specialization(self, specialization_id):
        return self.db.get(Specialization, specialization_id)

    def get_specializations(self):
        return self.db.query(Specialization).all()

    def update_specialization(self, specialization, **fields):
        for key, value in fields.items():
            setattr(specialization, key, value)
        self.db.flush()
        return specialization

    def delete_specialization(self, specialization):
        self.db.delete(specialization)

    def add_master_specialization(self, user_id, specialization_id):
        link = MasterSpecialization(user_id=user_id,
                                    specialization_id=specialization_id)
        self.db.add(link)
        self.db.flush()
        return link

    def get_master_specialization(self, user_id, specialization_id):
        return self.db.get(MasterSpecialization, (user_id, specialization_id))

    def get_specializations_of_master(self, user_id):
        return (self.db.query(Specialization)
                .join(MasterSpecialization,
                      MasterSpecialization.specialization_id == Specialization.id)
                .filter(MasterSpecialization.user_id == user_id)
                .all())

    def get_masters_by_specialization(self, specialization_id):
        return (self.db.query(User)
                .join(MasterSpecialization,
                      MasterSpecialization.user_id == User.id)
                .filter(MasterSpecialization.specialization_id == specialization_id)
                .all())

    def remove_master_specialization(self, user_id, specialization_id):
        link = self.db.get(MasterSpecialization, (user_id, specialization_id))
        if link is not None:
            self.db.delete(link)
            
    def add_token(self, user_id, key):
        link = Token(user_id = user_id, key = key)
        
        self.db.add(link)
        self.db.flush()
        return link
    
    def get_token(self, key):
        return self.db.query(Token).filter(Token.key == key).first()
    
    def get_user_by_key(self, key):
        return(self.db.query(User)
               .join(Token,
                    Token.user_id == User.id)
               .filter(Token.key == key)
               .first()
               )
    def get_tokens_by_user(self, user_id):
        return (
            self.db.query(Token)
            .filter(Token.user_id == user_id)
            .all()
        )
    def remove_token(self, token):
        self.db.delete(token)
    def remove_all_tokens(self, user_id):
        tokens = self.get_tokens_by_user(user_id)
        for token in tokens:
            self.db.delete(token)

class OrderCommands:
    def __init__(self, db):
        self.db = db

    def create_order(self, order_number, user_id, device_id, status_id,
                     malfunction, master_id=None):
        order = Order(order_number=order_number, user_id=user_id,
                      device_id=device_id, status_id=status_id,
                      malfunction=malfunction, master_id=master_id)
        self.db.add(order)
        self.db.flush()
        return order

    def get_order(self, order_id):
        return self.db.get(Order, order_id)

    def get_orders(self):
        return self.db.query(Order).all()

    def get_orders_by_user(self, user_id):
        return self.db.query(Order).filter(Order.user_id == user_id).all()

    def get_orders_by_master(self, master_id):
        return self.db.query(Order).filter(Order.master_id == master_id).all()

    def get_orders_by_status(self, status_id):
        return self.db.query(Order).filter(Order.status_id == status_id).all()

    def update_order(self, order, **fields):
        for key, value in fields.items():
            setattr(order, key, value)
        self.db.flush()
        return order

    def delete_order(self, order):
        self.db.delete(order)

    def create_order_item(self, order_id, catalog_item_id, quantity, price_at_order):
        item = OrderItem(order_id=order_id, catalog_item_id=catalog_item_id,
                         quantity=quantity, price_at_order=price_at_order)
        self.db.add(item)
        self.db.flush()
        return item

    def get_order_item(self, order_item_id):
        return self.db.get(OrderItem, order_item_id)

    def get_order_items_by_order(self, order_id):
        return self.db.query(OrderItem).filter(OrderItem.order_id == order_id).all()

    def update_order_item(self, order_item, **fields):
        for key, value in fields.items():
            setattr(order_item, key, value)
        self.db.flush()
        return order_item

    def delete_order_item(self, order_item):
        self.db.delete(order_item)

    def add_status_history(self, order_id, status_id):
        history = OrderStatusHistory(order_id=order_id, status_id=status_id)
        self.db.add(history)
        self.db.flush()
        return history

    def get_status_history(self, order_id):
        return (self.db.query(OrderStatusHistory)
                .filter(OrderStatusHistory.order_id == order_id)
                .order_by(OrderStatusHistory.id)
                .all())

    def create_status(self, name, sort_order=0):
        status = Status(name=name, sort_order=sort_order)
        self.db.add(status)
        self.db.flush()
        return status

    def get_status(self, status_id):
        return self.db.get(Status, status_id)

    def get_statuses(self):
        return self.db.query(Status).order_by(Status.sort_order).all()

    def get_status_by_name(self, name):
        return self.db.query(Status).filter(Status.name == name).first()

    def update_status(self, status, **fields):
        for key, value in fields.items():
            setattr(status, key, value)
        self.db.flush()
        return status

    def delete_status(self, status):
        self.db.delete(status)


class CatalogCommands:
    def __init__(self, db):
        self.db = db

    def create_category(self, name, description):
        category = Category(name=name, description=description)
        self.db.add(category)
        self.db.flush()
        return category

    def get_category(self, category_id):
        return self.db.get(Category, category_id)

    def get_categories(self):
        return self.db.query(Category).all()

    def get_category_by_name(self, name):
        return self.db.query(Category).filter(Category.name == name).first()

    def update_category(self, category, **fields):
        for key, value in fields.items():
            setattr(category, key, value)
        self.db.flush()
        return category

    def delete_category(self, category):
        self.db.delete(category)

    def create_catalog_item(self, name, item_type, category_id, description,
                            price, lead_time, average_rating=0,
                            stock_qty=0):
        item = CatalogItem(name=name, item_type=item_type, category_id=category_id,
                           description=description, price=price, lead_time=lead_time,
                           average_rating=average_rating,
                           stock_qty=stock_qty)
        self.db.add(item)
        self.db.flush()
        return item

    def get_catalog_item(self, catalog_item_id):
        return self.db.get(CatalogItem, catalog_item_id)

    def get_catalog_items(self):
        return self.db.query(CatalogItem).all()

    def get_catalog_items_by_category(self, category_id):
        return self.db.query(CatalogItem).filter(
            CatalogItem.category_id == category_id
        ).all()

    def get_catalog_items_by_type(self, item_type):
        return self.db.query(CatalogItem).filter(
            CatalogItem.item_type == item_type
        ).all()

    def search_catalog_items(self, text):
        return self.db.query(CatalogItem).filter(
            CatalogItem.name.ilike(f"%{text}%")
        ).all()

    def update_catalog_item(self, catalog_item, **fields):
        for key, value in fields.items():
            setattr(catalog_item, key, value)
        self.db.flush()
        return catalog_item

    def delete_catalog_item(self, catalog_item):
        self.db.delete(catalog_item)


class PhotoCommands:
    def __init__(self, db):
        self.db = db

    def create_photo(self, catalog_item_id, file_path, endpoint_path):
        photo = CatalogPhoto(catalog_item_id=catalog_item_id, file_path=file_path,
                             endpoint_path=endpoint_path)
        self.db.add(photo)
        self.db.flush()
        return photo

    def get_photo(self, photo_id):
        return self.db.get(CatalogPhoto, photo_id)

    def get_photos_by_item(self, catalog_item_id):
        return (self.db.query(CatalogPhoto)
                .filter(CatalogPhoto.catalog_item_id == catalog_item_id)
                .order_by(CatalogPhoto.id)
                .all())

    def update_photo(self, photo, **fields):
        for key, value in fields.items():
            setattr(photo, key, value)
        self.db.flush()
        return photo

    def delete_photo(self, photo):
        self.db.delete(photo)


class ReviewCommands:
    def __init__(self, db):
        self.db = db

    def create_review(self, user_id, catalog_item_id, rating, review_text,
                      order_id=None, master_id=None):
        review = Review(user_id=user_id, catalog_item_id=catalog_item_id,
                        rating=rating, review_text=review_text,
                        order_id=order_id, master_id=master_id)
        self.db.add(review)
        self.db.flush()
        return review

    def get_review(self, review_id):
        return self.db.get(Review, review_id)

    def get_reviews(self):
        return self.db.query(Review).all()

    def get_reviews_by_item(self, catalog_item_id):
        return self.db.query(Review).filter(
            Review.catalog_item_id == catalog_item_id
        ).all()

    def get_reviews_by_master(self, master_id):
        return self.db.query(Review).filter(Review.master_id == master_id).all()

    def get_reviews_by_user(self, user_id):
        return self.db.query(Review).filter(Review.user_id == user_id).all()

    def update_review(self, review, **fields):
        for key, value in fields.items():
            setattr(review, key, value)
        self.db.flush()
        return review

    def delete_review(self, review):
        self.db.delete(review)
