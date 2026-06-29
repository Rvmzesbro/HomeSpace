CREATE TABLE IF NOT EXISTS users (
    id uuid PRIMARY KEY,
    full_name varchar(160) NOT NULL,
    email varchar(255) NOT NULL UNIQUE,
    password_hash text NOT NULL,
    phone varchar(64) NOT NULL DEFAULT '',
    city varchar(120) NOT NULL DEFAULT 'Москва',
    avatar_url text NOT NULL DEFAULT '',
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS listings (
    id uuid PRIMARY KEY,
    owner_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    deal_type varchar(32) NOT NULL,
    object_type varchar(32) NOT NULL,
    title varchar(220) NOT NULL,
    city varchar(120) NOT NULL,
    address varchar(255) NOT NULL,
    district varchar(120) NOT NULL,
    metro_station varchar(120) NOT NULL,
    metro_minutes integer NOT NULL,
    price numeric(14, 2) NOT NULL,
    rooms integer NOT NULL,
    area numeric(8, 2) NOT NULL,
    floor integer NOT NULL,
    total_floors integer NOT NULL,
    year_built integer NOT NULL,
    description text NOT NULL,
    latitude numeric(10, 7) NOT NULL,
    longitude numeric(10, 7) NOT NULL,
    is_verified boolean NOT NULL DEFAULT false,
    is_deleted boolean NOT NULL DEFAULT false,
    published_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS listing_images (
    id uuid PRIMARY KEY,
    listing_id uuid NOT NULL REFERENCES listings(id) ON DELETE CASCADE,
    image_url text NOT NULL,
    sort_order integer NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS listing_amenities (
    id uuid PRIMARY KEY,
    listing_id uuid NOT NULL REFERENCES listings(id) ON DELETE CASCADE,
    name varchar(120) NOT NULL
);

CREATE TABLE IF NOT EXISTS favorites (
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    listing_id uuid NOT NULL REFERENCES listings(id) ON DELETE CASCADE,
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (user_id, listing_id)
);

CREATE TABLE IF NOT EXISTS chats (
    id uuid PRIMARY KEY,
    listing_id uuid NOT NULL REFERENCES listings(id) ON DELETE CASCADE,
    buyer_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    seller_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    created_at timestamptz NOT NULL DEFAULT now(),
    last_message_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (listing_id, buyer_id, seller_id)
);

CREATE TABLE IF NOT EXISTS messages (
    id uuid PRIMARY KEY,
    chat_id uuid NOT NULL REFERENCES chats(id) ON DELETE CASCADE,
    sender_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    text text NOT NULL,
    sent_at timestamptz NOT NULL DEFAULT now(),
    read_at timestamptz
);

CREATE INDEX IF NOT EXISTS idx_listings_search
    ON listings (city, district, metro_station, deal_type, object_type);

CREATE INDEX IF NOT EXISTS idx_listings_price
    ON listings (price);

CREATE INDEX IF NOT EXISTS idx_messages_chat_sent_at
    ON messages (chat_id, sent_at);
