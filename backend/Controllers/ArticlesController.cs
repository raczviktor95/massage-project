using MassageProject.Api.Data;
using MassageProject.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace MassageProject.Api.Controllers;

[ApiController]
[Route("api/articles")]
public sealed class ArticlesController : ControllerBase
{
    private readonly IMongoRepository<Article> _repository;
    private readonly IMongoCollection<Article> _articles;

    public ArticlesController(IMongoRepository<Article> repository, IMongoDatabase database)
    {
        _repository = repository;
        _articles = database.GetCollection<Article>("articles");
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Article>>> GetPublic(CancellationToken cancellationToken)
    {
        var items = await _articles
            .Find(x => x.Active)
            .SortByDescending(x => x.PublishedAtUtc)
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [Authorize(Roles = "admin")]
    [HttpGet("admin")]
    public async Task<ActionResult<IEnumerable<Article>>> GetAdmin(CancellationToken cancellationToken)
    {
        var items = await _articles
            .Find(Builders<Article>.Filter.Empty)
            .SortByDescending(x => x.PublishedAtUtc)
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [Authorize(Roles = "admin")]
    [HttpGet("{id}")]
    public async Task<ActionResult<Article>> GetById(string id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [Authorize(Roles = "admin")]
    [HttpPost]
    public async Task<ActionResult<Article>> Create([FromBody] Article article, CancellationToken cancellationToken)
    {
        Normalize(article);
        var created = await _repository.CreateAsync(article, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [Authorize(Roles = "admin")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] Article article, CancellationToken cancellationToken)
    {
        Normalize(article);
        var updated = await _repository.UpdateAsync(id, article, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [Authorize(Roles = "admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var deleted = await _repository.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    private static void Normalize(Article article)
    {
        article.Title = article.Title.Trim();
        article.Summary = string.IsNullOrWhiteSpace(article.Summary) ? null : article.Summary.Trim();
        article.HtmlContent = article.HtmlContent.Trim();
        article.ImageUrl = string.IsNullOrWhiteSpace(article.ImageUrl) ? null : article.ImageUrl.Trim();
        if (article.PublishedAtUtc == default)
        {
            article.PublishedAtUtc = DateTime.UtcNow;
        }
    }
}
