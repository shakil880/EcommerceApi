using System.Security.Claims;
using EcommerceApi.Data;
using EcommerceApi.DTOs.Cart;
using EcommerceApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Controllers;

[ApiController]
[Authorize]
[Route("api/cart")]
public sealed class CartController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CartDto>> Get(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var cart = await GetCartAsync(userId, cancellationToken);
        return Ok(ToCartDto(cart));
    }

    [HttpPost("items")]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartDto>> AddItem(
        CartItemRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var product = await dbContext.Products
            .FirstOrDefaultAsync(item => item.Id == request.ProductId, cancellationToken);
        if (product is null)
        {
            return NotFound(new ProblemDetails { Title = "Product not found." });
        }

        var cart = await GetCartAsync(userId, cancellationToken);
        var cartItem = cart.Items.FirstOrDefault(item => item.ProductId == product.Id);
        var resultingQuantity = request.Quantity + (cartItem?.Quantity ?? 0);
        if (resultingQuantity > product.Stock)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Insufficient stock.",
                Detail = $"Only {product.Stock} unit(s) are currently available."
            });
        }

        if (cartItem is null)
        {
            cart.Items.Add(new CartItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = request.Quantity
            });
        }
        else
        {
            cartItem.Quantity = resultingQuantity;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToCartDto(cart));
    }

    [HttpPut("items/{itemId:int}")]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CartDto>> UpdateItem(
        int itemId,
        UpdateCartItemRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var cart = await GetCartAsync(userId, cancellationToken);
        var cartItem = cart.Items.FirstOrDefault(item => item.Id == itemId);
        if (cartItem?.Product is null)
        {
            return NotFound();
        }

        if (request.Quantity > cartItem.Product.Stock)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Insufficient stock.",
                Detail = $"Only {cartItem.Product.Stock} unit(s) are currently available."
            });
        }

        cartItem.Quantity = request.Quantity;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToCartDto(cart));
    }

    [HttpDelete("items/{itemId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItem(int itemId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var cart = await GetCartAsync(userId, cancellationToken);
        var cartItem = cart.Items.FirstOrDefault(item => item.Id == itemId);
        if (cartItem is null)
        {
            return NotFound();
        }

        dbContext.CartItems.Remove(cartItem);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<Cart> GetCartAsync(string userId, CancellationToken cancellationToken)
    {
        var cart = await dbContext.Carts
            .Include(item => item.Items)
            .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken);

        if (cart is not null)
        {
            return cart;
        }

        cart = new Cart { UserId = userId };
        dbContext.Carts.Add(cart);
        await dbContext.SaveChangesAsync(cancellationToken);
        return cart;
    }

    private static CartDto ToCartDto(Cart cart)
    {
        var items = cart.Items
            .Where(item => item.Product is not null)
            .Select(item => new CartItemDto(
                item.Id,
                item.ProductId,
                item.Product!.Name,
                item.Product.ImageUrl,
                item.Quantity,
                item.Product.Price,
                item.Product.Price * item.Quantity))
            .ToList();

        return new CartDto(cart.Id, items, items.Sum(item => item.LineTotal));
    }
}
