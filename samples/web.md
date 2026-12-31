# ASP.NET Core

## Які бувають часи життя сервісів у DI?
<!-- also: Service lifetimes in DI? | Transient, Scoped, Singleton -->
| Час життя | Коли створюється |
|---|---|
| Transient | щоразу, коли просять |
| Scoped | один раз на HTTP-запит |
| Singleton | один раз на весь застосунок |

Singleton не повинен тримати Scoped-сервіс: той житиме довше за свій запит.

## У якому порядку працює middleware?
<!-- also: What is the middleware order? -->
У порядку реєстрації для запиту і у зворотному для відповіді. Тому `UseAuthentication` стоїть перед `UseAuthorization`.

# React

## Навіщо key у списках?
<!-- also: Why do lists need a key? -->
За `key` React упізнає елемент між рендерами. Якщо взяти індекс і видалити перший рядок, стан поля вводу перейде до сусіднього.

# SQL

## Чим WHERE відрізняється від HAVING?
<!-- also: WHERE vs HAVING? -->
`WHERE` відбирає рядки до групування, `HAVING` відбирає вже готові групи.

```sql
SELECT CustomerId, COUNT(*) AS Orders
FROM Orders
WHERE Status = 'Paid'
GROUP BY CustomerId
HAVING COUNT(*) > 5;
```
