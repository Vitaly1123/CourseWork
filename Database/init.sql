-- ============================================================
-- FurnacePro — Система обліку для виробництва пічного обладнання
-- Скрипт ініціалізації бази даних (DDL)
-- СУБД: PostgreSQL | БД: furnacepro_db
-- Нормалізація: 3NF
-- ============================================================

-- Створення бази даних (виконується окремо від pgAdmin або psql)
-- CREATE DATABASE furnacepro_db
--     WITH ENCODING = 'UTF8'
--     LC_COLLATE = 'uk_UA.UTF-8'
--     LC_CTYPE   = 'uk_UA.UTF-8';

-- ============================================================
-- Видалення таблиць у зворотному порядку залежностей
-- ============================================================
DROP TABLE IF EXISTS order_items CASCADE;
DROP TABLE IF EXISTS orders      CASCADE;
DROP TABLE IF EXISTS products    CASCADE;
DROP TABLE IF EXISTS categories  CASCADE;
DROP TABLE IF EXISTS clients     CASCADE;
DROP TABLE IF EXISTS employees   CASCADE;

-- ============================================================
-- 1. Категорії продукції
-- ============================================================
CREATE TABLE categories (
    category_id   SERIAL       PRIMARY KEY,
    category_name VARCHAR(100) NOT NULL UNIQUE,
    description   TEXT
);

COMMENT ON TABLE  categories               IS 'Довідник категорій пічного обладнання';
COMMENT ON COLUMN categories.category_id   IS 'PK — унікальний ідентифікатор категорії';
COMMENT ON COLUMN categories.category_name IS 'Назва категорії (унікальна)';
COMMENT ON COLUMN categories.description   IS 'Опис категорії';

-- ============================================================
-- 2. Продукція (вироби)
-- ============================================================
CREATE TABLE products (
    product_id   SERIAL        PRIMARY KEY,
    product_name VARCHAR(150)  NOT NULL,
    category_id  INT           NOT NULL,
    unit_price   NUMERIC(12,2) NOT NULL CHECK (unit_price > 0),
    weight_kg    NUMERIC(8,2),
    description  TEXT,
    stock_quantity INT         NOT NULL DEFAULT 0 CHECK (stock_quantity >= 0),
    is_active    BOOLEAN       NOT NULL DEFAULT TRUE,
    created_at   TIMESTAMP     NOT NULL DEFAULT NOW(),

    CONSTRAINT fk_products_category
        FOREIGN KEY (category_id) REFERENCES categories (category_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE INDEX idx_products_category ON products (category_id);

COMMENT ON TABLE  products              IS 'Каталог пічного обладнання';
COMMENT ON COLUMN products.product_id   IS 'PK — унікальний ідентифікатор виробу';
COMMENT ON COLUMN products.unit_price   IS 'Ціна за одиницю, грн';
COMMENT ON COLUMN products.weight_kg    IS 'Вага виробу, кг';
COMMENT ON COLUMN products.stock_quantity IS 'Кількість на складі';
COMMENT ON COLUMN products.is_active    IS 'Чи виробляється (активний)';

-- ============================================================
-- 3. Працівники
-- ============================================================
CREATE TABLE employees (
    employee_id SERIAL       PRIMARY KEY,
    last_name   VARCHAR(80)  NOT NULL,
    first_name  VARCHAR(80)  NOT NULL,
    patronymic  VARCHAR(80),
    position    VARCHAR(100) NOT NULL,
    phone       VARCHAR(20),
    email       VARCHAR(120),
    hire_date   DATE         NOT NULL DEFAULT CURRENT_DATE,
    salary      NUMERIC(10,2) CHECK (salary >= 0)
);

COMMENT ON TABLE  employees             IS 'Реєстр працівників підприємства';
COMMENT ON COLUMN employees.employee_id IS 'PK — унікальний ідентифікатор працівника';
COMMENT ON COLUMN employees.patronymic  IS 'По батькові';

-- ============================================================
-- 4. Клієнти
-- ============================================================
CREATE TABLE clients (
    client_id    SERIAL        PRIMARY KEY,
    company_name VARCHAR(200)  NOT NULL,
    contact_name VARCHAR(150),
    phone        VARCHAR(20),
    email        VARCHAR(120),
    address      TEXT,
    discount     NUMERIC(5,2)  NOT NULL DEFAULT 0 CHECK (discount >= 0 AND discount <= 100),
    registered_at TIMESTAMP    NOT NULL DEFAULT NOW()
);

COMMENT ON TABLE  clients            IS 'Реєстр клієнтів (юридичні та фізичні особи)';
COMMENT ON COLUMN clients.client_id  IS 'PK — унікальний ідентифікатор клієнта';
COMMENT ON COLUMN clients.discount   IS 'Відсоток знижки клієнта (0–100)';

-- ============================================================
-- 5. Замовлення
-- ============================================================
CREATE TABLE orders (
    order_id     SERIAL        PRIMARY KEY,
    order_date   TIMESTAMP     NOT NULL DEFAULT NOW(),
    client_id    INT           NOT NULL,
    employee_id  INT           NOT NULL,
    status       VARCHAR(30)   NOT NULL DEFAULT 'Новий'
                     CHECK (status IN ('Новий','В обробці','Виконується','Виконано','Скасовано')),
    total_amount NUMERIC(14,2) NOT NULL DEFAULT 0 CHECK (total_amount >= 0),
    notes        TEXT,

    CONSTRAINT fk_orders_client
        FOREIGN KEY (client_id)   REFERENCES clients   (client_id)
        ON UPDATE CASCADE ON DELETE RESTRICT,

    CONSTRAINT fk_orders_employee
        FOREIGN KEY (employee_id) REFERENCES employees (employee_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE INDEX idx_orders_client   ON orders (client_id);
CREATE INDEX idx_orders_employee ON orders (employee_id);
CREATE INDEX idx_orders_date     ON orders (order_date);

COMMENT ON TABLE  orders            IS 'Журнал замовлень';
COMMENT ON COLUMN orders.order_id   IS 'PK — унікальний ідентифікатор замовлення';
COMMENT ON COLUMN orders.status     IS 'Статус: Новий / В роботі / Виконано / Скасовано';

-- ============================================================
-- 6. Позиції замовлення (деталізація)
-- ============================================================
CREATE TABLE order_items (
    item_id    SERIAL        PRIMARY KEY,
    order_id   INT           NOT NULL,
    product_id INT           NOT NULL,
    quantity   INT           NOT NULL CHECK (quantity > 0),
    unit_price NUMERIC(12,2) NOT NULL CHECK (unit_price > 0),
    discount   NUMERIC(5,2)  NOT NULL DEFAULT 0 CHECK (discount >= 0 AND discount <= 100),
    line_total NUMERIC(14,2) GENERATED ALWAYS AS (
                   ROUND(unit_price * quantity * (1 - discount / 100), 2)
               ) STORED,

    CONSTRAINT fk_items_order
        FOREIGN KEY (order_id)   REFERENCES orders   (order_id)
        ON UPDATE CASCADE ON DELETE CASCADE,

    CONSTRAINT fk_items_product
        FOREIGN KEY (product_id) REFERENCES products (product_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE INDEX idx_items_order   ON order_items (order_id);
CREATE INDEX idx_items_product ON order_items (product_id);

COMMENT ON TABLE  order_items            IS 'Рядки (позиції) замовлення';
COMMENT ON COLUMN order_items.unit_price IS 'Ціна на момент оформлення';
COMMENT ON COLUMN order_items.discount   IS 'Знижка клієнта, застосована до рядка';
COMMENT ON COLUMN order_items.line_total IS 'Обчислюване поле: unit_price * quantity * (1 - discount/100)';

-- ============================================================
-- Готово. Наступний крок: виконати insert.sql
-- ============================================================
