using E_Commerce.API.Authentication;
using E_Commerce.API.Filters;
using E_Commerce.API.Responses;
using E_Commerce.Application.Common.Results;
using E_Commerce.Application.Payments;
using E_Commerce.Application.Payments.Dtos;
using E_Commerce.Domain.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text;

namespace E_Commerce.API.Endpoints.Payments;

/// <summary>
/// Payment routes. The first needs a login and returns the secret the browser uses to pay Stripe directly.
/// The webhook is anonymous because Stripe is not a logged-in user; its signature is what proves the call is genuine.
/// </summary>
internal sealed class PaymentEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("payments").WithTags("payments").NoStore();

        group.MapPost("{orderId:guid}", CreateOrReuseIntent)
            .RequireAuthorization()
            .WithSummary("Prepares the payment of one of the logged-in user's orders and returns the clientSecret for Stripe.js. " +
                "Calling it again returns the same payment.")
            .Produces<SuccessResponse<PaymentIntentDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapPost("webhook", ReceiveWebhook)
            .AllowAnonymous()
            .WithSummary("Stripe calls this when a payment succeeds or fails. The signature is verified before anything is read.")
            .Produces(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        group.MapPost("{orderId:guid}/refund", RefundOrder)
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.SuperAdmin))
            .WithSummary("Refunds a paid order in full. Admin only. Repeating the call returns the same refund.")
            .Produces<SuccessResponse<RefundDto>>()
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> CreateOrReuseIntent(Guid orderId, ClaimsPrincipal user,
        IPaymentService service, CancellationToken ct)
            => (await service.CreateOrReuseIntentAsync(user.GetUserId(), orderId, ct))
                .ToApiResult("Payment prepared successfully.");

    private static async Task<IResult> ReceiveWebhook(HttpRequest request,
        [FromHeader(Name = "Stripe-Signature")] string? signature,
        IPaymentService service, ILogger<PaymentEndpoints> logger, CancellationToken ct)
    {
        // The exact bytes Stripe signed, as text. Never bind this to an object.
        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        var rawBody = await reader.ReadToEndAsync(ct);

        var result = await service.HandleWebhookAsync(rawBody, signature, ct);

        switch (result)
        {
            case Error error:
                logger.LogWarning("Rejected a payment webhook: {Code}", error.Code);
                Result failure = error;
                return failure.ToApiResult();

            case WebhookOutcome.PaidAfterCancellation:
                logger.LogWarning("Money arrived for a cancelled order. Decide whether to refund or fulfil it.");
                break;

            case WebhookOutcome outcome:
                logger.LogInformation("Payment webhook handled: {Outcome}", outcome);
                break;
        }

        return Results.Ok();
    }

    private static async Task<IResult> RefundOrder(Guid orderId, IPaymentService service,
        CancellationToken ct)
            => (await service.RefundAsync(orderId, ct)).ToApiResult("Order refunded successfully.");
}