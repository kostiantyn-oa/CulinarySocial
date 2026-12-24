using CulinarySocial.Api.Auth;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Blog;
using CulinarySocial.Application.Features.Blog.Common;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.LikeRecipe;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

public sealed record PostBody(string? Title, Guid? CoverId, string? ContentHtml, IReadOnlyList<Guid>? TagIds)
{
    internal SavePostRequest ToRequest() => new(Title ?? string.Empty, CoverId, ContentHtml, TagIds ?? []);
}

/// <summary>Блог: читають усі, пишуть лише верифіковані кухарі.</summary>
[ApiController]
[Route("api/posts")]
public sealed class PostsController(ISender sender) : ControllerBase
{
    /// <summary>Опубліковані пости, новіші першими: ?tag=slug, ?author=username.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<BlogPostCardDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BlogPostCardDto>>> GetList(
        [FromQuery] string? tag, [FromQuery] string? author, [FromQuery] int page = 1,
        [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetPostsQuery(tag, author, page, pageSize), cancellationToken));

    /// <summary>Теги для фільтра стрічки — з кількістю постів.</summary>
    [HttpGet("tags")]
    [ProducesResponseType<IReadOnlyList<TagCountDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TagCountDto>>> GetTags(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetPostTagsQuery(), cancellationToken));

    /// <summary>Чернетку бачить лише автор, прихований пост — ще й модератори; іншим — 404.</summary>
    [HttpGet("{slug}")]
    [ProducesResponseType<BlogPostDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BlogPostDto>> GetBySlug(string slug, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetPostQuery(slug), cancellationToken));

    [HttpGet("{id:guid}/edit")]
    [Authorize]
    [ProducesResponseType<BlogPostEditorDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BlogPostEditorDto>> GetForEdit(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetPostForEditQuery(id), cancellationToken));

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Chef)]
    [ProducesResponseType<BlogPostEditorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BlogPostEditorDto>> Create(PostBody body, CancellationToken cancellationToken)
    {
        var post = await sender.Send(new CreatePostCommand(body.ToRequest()), cancellationToken);
        return CreatedAtAction(nameof(GetForEdit), new { id = post.Id }, post);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.Chef)]
    [ProducesResponseType<BlogPostEditorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BlogPostEditorDto>> Update(Guid id, PostBody body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UpdatePostCommand(id, body.ToRequest()), cancellationToken));

    [HttpPost("{id:guid}/publish")]
    [Authorize(Policy = AuthorizationPolicies.Chef)]
    [ProducesResponseType<BlogPostEditorDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BlogPostEditorDto>> Publish(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new PublishPostCommand(id), cancellationToken));

    /// <summary>Видалити свій пост можна й тоді, коли роль кухаря вже знято.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeletePostCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/like")]
    [Authorize]
    [ProducesResponseType<LikeStateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LikeStateDto>> Like(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new LikePostCommand(id), cancellationToken));

    [HttpDelete("{id:guid}/like")]
    [Authorize]
    [ProducesResponseType<LikeStateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LikeStateDto>> Unlike(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UnlikePostCommand(id), cancellationToken));
}
