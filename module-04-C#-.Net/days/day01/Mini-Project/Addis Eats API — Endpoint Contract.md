# Addis Eats API — Endpoint Contract (`v1`)

A clean contract for **Addis Eats** before writing any implementation code. Every route lives under `/api/v1`, uses plural nouns with no action verbs in paths, places resource IDs in the path, and puts filtering parameters in the query string.

---

## `endpoints.md`

| Method | Path | Purpose | Success | Failure |
| --- | --- | --- | --- | --- |
| `GET` | `/api/v1/restaurants` | List restaurants, optionally filtered by zone (`?zone=Bole`) or open status (`?open=true`). | `200 OK` | `400 Bad Request` |
| `POST` | `/api/v1/restaurants` | Register a new restaurant profile in the Addis Eats directory. | `201 Created` | `400 Bad Request` |
| `GET` | `/api/v1/restaurants/{restaurant_id}` | Fetch details for a single restaurant by its identifier. | `200 OK` | `404 Not Found` |
| `PATCH` | `/api/v1/restaurants/{restaurant_id}` | Update restaurant metadata such as operating hours or delivery zone. | `200 OK` | `403 Forbidden` |
| `GET` | `/api/v1/restaurants/{restaurant_id}/menu-items` | List menu items for a restaurant, optionally filtered by category (`?category=mains`) or availability (`?available=true`). | `200 OK` | `404 Not Found` |
| `POST` | `/api/v1/restaurants/{restaurant_id}/menu-items` | Add a new dish or combo to a restaurant's menu. | `201 Created` | `403 Forbidden` |
| `PATCH` | `/api/v1/menu-items/{menu_item_id}` | Update a menu item's price, description, or availability flag. | `200 OK` | `404 Not Found` |
| `DELETE` | `/api/v1/menu-items/{menu_item_id}` | Remove a menu item from a restaurant's catalog. | `204 No Content` | `404 Not Found` |
| `GET` | `/api/v1/orders` | List orders visible to the caller, filtered by status (`?status=preparing`) or restaurant (`?restaurant_id=14`). | `200 OK` | `401 Unauthorized` |
| `POST` | `/api/v1/orders` | Place a new food order with selected menu items and delivery details. | `201 Created` | `400 Bad Request` |
| `GET` | `/api/v1/orders/{order_id}` | Retrieve the current state and line items of a specific order. | `200 OK` | `404 Not Found` |
| `PATCH` | `/api/v1/orders/{order_id}` | Transition an order's state (such as `confirmed`, `preparing`, or `cancelled`). | `200 OK` | `409 Conflict` |
| `POST` | `/api/v1/orders/{order_id}/payments` | Initiate a payment attempt (such as TeleBirr) against an order. | `201 Created` | `402 Payment Required` |
| `GET` | `/api/v1/payments/{payment_id}` | Check the settlement status of a specific payment record. | `200 OK` | `404 Not Found` |
| `POST` | `/api/v1/sessions` | Issue a new authentication session token from valid user credentials. | `201 Created` | `401 Unauthorized` |
| `DELETE` | `/api/v1/sessions/{session_id}` | Revoke an active session on sign-out. | `204 No Content` | `401 Unauthorized` |

---

## Contract Checklist

* **No verbs in paths:** Every segment is a noun or identifier (`/restaurants`, `/menu-items`, `/orders`, `/payments`, `/sessions`).
* **Plural collections:** Every collection resource uses a plural noun (`restaurants`, `menu-items`, `orders`, `payments`, `sessions`).
* **Identifiers vs. filters:** IDs sit in path parameters (`{restaurant_id}`, `{menu_item_id}`, `{order_id}`, `{payment_id}`, `{session_id}`), while filters (`zone`, `open`, `category`, `available`, `status`, `restaurant_id`) belong in the query string.
* **Creation status codes:** Every `POST` that creates a resource returns `201 Created`, never `200 OK`.
* **Caller errors vs. server faults:** Invalid payloads or bad parameters map to `4xx` codes (`400`, `401`, `402`, `403`, `404`, `409`), reserving `500` strictly for unexpected server failures.