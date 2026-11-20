1. What Is a Server?
Think of a server as a restaurant kitchen that stays open 24/7. When you tap an app or open a webpage, your phone sends a little order slip to that kitchen asking for something specific—maybe a menu, a photo, or your account balance. Workers inside read the slip, put together exactly what you asked for, and send a tray right back to your screen. Thousands of people can send slips at the exact same time, and the kitchen keeps every order straight so nobody ends up with someone else's food.


2. Browser Network Tab Sample
Opening a typical web app with DevTools open gives you requests like these:

Request 1: GET | /api/v1/feed?page=1 | 200 | No request body

Request 2: POST | /api/v1/telemetry/events | 204 | Yes (a small JSON event payload)

Request 3: GET | /assets/app-bundle.js | 304 | No request body

3. Headers for GET /api/v1/feed?page=1
Request Headers
Host: Tells the network which domain this request is actually meant for.

Authorization: Carries my login token so the backend knows who I am.

Accept: Lets the server know I'm expecting JSON back, not HTML.

Accept-Encoding: Tells the server it can compress the response (gzip or br) to load faster.

Response Headers
Content-Type: Confirms the response coming back is JSON text.

Cache-Control: Tells the browser how long it's allowed to reuse this response before asking again.

Content-Encoding: Shows the payload was compressed with Brotli (br) before being sent over the wire.

X-Request-Id: A unique tracking ID the backend stamps on the response in case we need to look up logs later.

4. Hand-Written HTTP Request
HTTP


POST /api/v1/restaurants/14/orders HTTP/1.1
Host: api.example-delivery.et
Content-Type: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.sample
X-Zone: Bole

{
  "restaurantId": 14,
  "zone": "Bole",
  "paymentMethod": "TeleBirr",
  "items": [
    {
      "menuItemId": 7,
      "quantity": 2
    }
  ]
}
5. Status-Code Judgement
(a) List of restaurants returned — 200 OK: Everything worked and the list you asked for is right there in the body.

(b) Order created — 201 Created: The request succeeded and a brand-new order now exists on the server.

(c) Order cancelled, nothing returned — 204 No Content: The cancellation went through fine, and there's simply nothing left to send back.

(d) qty field arrives as "two" — 400 Bad Request (or 422 Unprocessable Entity): The client sent text where a number was required, so the input fails validation.

(e) Auth token expired — 401 Unauthorized: Your login token is stale, so the server doesn't know who you are anymore—you need to log in or refresh first.

(f) Courier attempts to edit a menu — 403 Forbidden: The server knows who you are, you're just not allowed to touch menu items as a courier.

(g) Order 99999 does not exist — 404 Not Found: That order ID doesn't exist anywhere on the server.

(h) Unhandled exception thrown — 500 Internal Server Error: Something broke inside our own backend code while trying to handle the request.

6. Public API Contract & Undocumented Risk
Looking at the GitHub REST API (/repos/{owner}/{repo}/issues):

Three Things It Promises
Consistent JSON fields: Every issue object comes back with the same documented keys (id, title, state, user), so my parser won't randomly break.

Predictable status codes: It uses standard HTTP codes cleanly—200 when data is found, 404 when a repo or issue doesn't exist, and 403/429 when I hit a limit.

Pagination links: Whenever there are too many issues for one page, the Link header hands me the exact URL for the next page.
