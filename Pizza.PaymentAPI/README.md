# Pizza.PaymentAPI

`Pizza.PaymentAPI` is an ASP.NET Core .NET 9 service that processes payment requests from `Pizza.OrderAPI`.

## Endpoint

| Method | Route | Authorization | Description |
| --- | --- | --- | --- |
| `POST` | `/api/Payment` | Anonymous (intended for internal use only) | Processes a payment for an order and returns a payment reference number. |

The endpoint is currently anonymous because service-to-service authentication has not yet been implemented. It is not intended for direct public client use. Once service-to-service authentication is available, this endpoint should require it.

### Request

```json
{
  "orderId": 1,
  "amount": 24.99,
  "mode": "Card"
}
```

Supported payment modes are `Card`, `Cash`, and `Upi`.

### Response

A successful request returns `200 OK`:

```json
{
  "success": true,
  "refNo": "PAY-001",
  "error": null
}
```

Invalid requests return `400 Bad Request`. Processing failures return `500 Internal Server Error`.

## Integration flow

`Pizza.OrderAPI` calls `POST /api/Payment` during checkout. A customer may check out only a cart they own; an `Employee` or `Admin` may check out any cart. Payment API authorization is currently anonymous and should be treated as an internal integration boundary until service-to-service authentication is added.
