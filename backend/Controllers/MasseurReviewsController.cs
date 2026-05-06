using MassageProject.Api.Contracts.MasseurReviews;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using Microsoft.AspNetCore.Authorization;
using MongoDB.Driver;

namespace MassageProject.Api.Controllers;

[ApiController]
[Route("api/masseur-reviews")]
public sealed class MasseurReviewsController : ControllerBase
{
    private readonly IMongoCollection<Customer> _customers;
    private readonly IMongoCollection<Masseur> _masseurs;
    private readonly IMongoCollection<MasseurReview> _reviews;
    private readonly IMongoCollection<User> _users;

    public MasseurReviewsController(IMongoDatabase database)
    {
        _customers = database.GetCollection<Customer>("customers");
        _masseurs = database.GetCollection<Masseur>("masseur");
        _reviews = database.GetCollection<MasseurReview>("masseurreviews");
        _users = database.GetCollection<User>("users");
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MasseurReviewSummary>>> GetPublic(CancellationToken cancellationToken)
    {
        var reviews = await _reviews
            .Find(Builders<MasseurReview>.Filter.Empty)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        var summaries = reviews
            .GroupBy(x => x.MasseurId)
            .Select(group => new MasseurReviewSummary
            {
                MasseurId = group.Key,
                AverageRating = Math.Round(group.Average(x => x.Rating), 1),
                ReviewCount = group.Count(),
                Reviews = group
                    .OrderByDescending(x => x.CreatedAt)
                    .Take(5)
                    .Select(ToItem)
                    .ToList()
            })
            .OrderByDescending(x => x.AverageRating)
            .ThenByDescending(x => x.ReviewCount)
            .ToList();

        return Ok(summaries);
    }

    [Authorize(Roles = "customer")]
    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<MasseurReviewItem>>> GetMine(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var reviews = await _reviews
            .Find(x => x.CustomerId == userId)
            .SortByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(reviews.Select(ToItem));
    }

    [Authorize(Roles = "customer")]
    [HttpPost]
    public async Task<ActionResult<MasseurReviewItem>> CreateOrUpdate([FromBody] CreateMasseurReviewRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var masseurId = request.MasseurId.Trim();
        if (string.IsNullOrWhiteSpace(masseurId))
        {
            return BadRequest(Message("A masszor azonositoja kotelezo."));
        }

        if (request.Rating is < 1 or > 5)
        {
            return BadRequest(Message("Az ertekeles 1 es 5 kozotti csillag lehet."));
        }

        var comment = string.IsNullOrWhiteSpace(request.Comment)
            ? null
            : request.Comment.Trim();
        if (comment?.Length > 800)
        {
            return BadRequest(Message("A hozzaszolas legfeljebb 800 karakter lehet."));
        }

        var masseurExists = await _masseurs
            .Find(x => x.UserId == masseurId && x.Active)
            .AnyAsync(cancellationToken);
        if (!masseurExists)
        {
            return BadRequest(Message("A megadott masszor nem erheto el."));
        }

        var customerName = await GetCustomerNameAsync(userId, cancellationToken);
        var existing = await _reviews
            .Find(x => x.CustomerId == userId && x.MasseurId == masseurId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null)
        {
            existing = new MasseurReview
            {
                MasseurId = masseurId,
                CustomerId = userId,
                CustomerName = customerName,
                Rating = request.Rating,
                Comment = comment,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _reviews.InsertOneAsync(existing, cancellationToken: cancellationToken);
            return CreatedAtAction(nameof(GetMine), new { id = existing.Id }, ToItem(existing));
        }

        existing.CustomerName = customerName;
        existing.Rating = request.Rating;
        existing.Comment = comment;
        existing.UpdatedAt = DateTime.UtcNow;

        await _reviews.ReplaceOneAsync(x => x.Id == existing.Id, existing, cancellationToken: cancellationToken);
        return Ok(ToItem(existing));
    }

    private async Task<string> GetCustomerNameAsync(string userId, CancellationToken cancellationToken)
    {
        var customer = await _customers
            .Find(x => x.UserId == userId)
            .FirstOrDefaultAsync(cancellationToken);

        var profileName = $"{customer?.FirstName} {customer?.LastName}".Trim();
        if (!string.IsNullOrWhiteSpace(profileName))
        {
            return profileName;
        }

        var user = await _users.Find(x => x.Id == userId).FirstOrDefaultAsync(cancellationToken);
        return user?.Username ?? "Vendeg";
    }

    private static MasseurReviewItem ToItem(MasseurReview review) =>
        new()
        {
            Id = review.Id,
            MasseurId = review.MasseurId,
            CustomerName = review.CustomerName,
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt
        };

    private static object Message(string message) => new { message };
}
