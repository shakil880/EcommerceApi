using System.Data;
using System.Security.Claims;
using EcommerceApi.Data;
using EcommerceApi.DTOs.Orders;
using EcommerceApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EcommerceApi.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public sealed class OrdersController(
    AppDbContext dbContext,
    ILogger<OrdersController> logger) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDto>> Checkout(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var cart = await dbContext.Carts
                .Include(item => item.Items)
                .ThenInclude(item => item.Product)
                .FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken);

            if (cart is null || cart.Items.Count == 0)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "The cart is empty.",
                    Detail = "Add at least one product before placing an order."
                });
            }

            var unavailableItem = cart.Items.FirstOrDefault(item =>
                item.Product is null || item.Quantity > item.Product.Stock);
            if (unavailableItem is not null)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Insufficient stock.",
                    Detail = "One or more cart items are no longer available in the requested quantity."
                });
            }

            var order = new Order
            {
                UserId = userId,
                ShippingAddress = request.ShippingAddress.Trim(),
                Status = "Pending",
                CreatedAt = DateTime.UtcNow,
                Items = cart.Items.Select(item => new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.Product!.Price
                }).ToList()
            };
            order.TotalAmount = order.Items.Sum(item => item.UnitPrice * item.Quantity);

            foreach (var item in cart.Items)
            {
                item.Product!.Stock -= item.Quantity;
            }

            dbContext.Orders.Add(order);
            dbContext.CartItems.RemoveRange(cart.Items);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var response = await GetOrderDtoAsync(order.Id, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = order.Id }, response);
        }
        catch (PostgresException exception) when (
            exception.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected)
        {
            logger.LogInformation(exception, "Concurrent inventory change prevented checkout for user {UserId}", userId);
            return Conflict(new ProblemDetails
            {
                Title = "Inventory changed during checkout.",
                Detail = "Review your cart and try again."
            });
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is PostgresException
            {
                SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected
            })
        {
            logger.LogInformation(exception, "Concurrent inventory change prevented checkout for user {UserId}", userId);
            return Conflict(new ProblemDetails
            {
                Title = "Inventory changed during checkout.",
                Detail = "Review your cart and try again."
            });
        }
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OrderDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetAll(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var query = dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .ThenInclude(item => item.Product)
            .AsQueryable();

        if (!User.IsInRole("Admin"))
        {
            query = query.Where(order => order.UserId == userId);
        }

        var orders = await query
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(orders.Select(ToOrderDto).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var query = dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .ThenInclude(item => item.Product)
            .Where(order => order.Id == id);

        if (!User.IsInRole("Admin"))
        {
            query = query.Where(order => order.UserId == userId);
        }

        var order = await query.FirstOrDefaultAsync(cancellationToken);
        return order is null ? NotFound() : Ok(ToOrderDto(order));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(
        int id,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders.FindAsync([id], cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        var isValidTransition = (order.Status, request.Status) switch
        {
            ("Pending", "Processing") => true,
            ("Processing", "Shipped") => true,
            ("Shipped", "Delivered") => true,
            _ => false
        };

        if (!isValidTransition)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Invalid order status transition.",
                Detail = $"An order in '{order.Status}' cannot transition to '{request.Status}'."
            });
        }

        order.Status = request.Status;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<OrderDto> GetOrderDtoAsync(int id, CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .ThenInclude(item => item.Product)
            .Where(order => order.Id == id)
            .SingleAsync(cancellationToken);

        return ToOrderDto(order);
    }

    private static OrderDto ToOrderDto(Order order)
    {
        return new OrderDto(
            order.Id,
            order.UserId,
            order.TotalAmount,
            order.ShippingAddress,
            order.Status,
            order.CreatedAt,
            order.Items.Select(item => new OrderItemDto(
                item.ProductId,
                item.Product?.Name ?? "Unavailable product",
                item.Quantity,
                item.UnitPrice,
                item.UnitPrice * item.Quantity)).ToList());
    }
}
