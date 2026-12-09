using FluentValidation;
using MediatR;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.IntegrationCredentials;

// ============================ OpenAI =======================================
// PHP parity: the old admin's SEO "Generate" button (core AiController@ajaxMeta) used an OpenAI key.

public class OpenAiCredentialDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; }
    public bool IsProduction { get; set; }
    public string? BaseUrl { get; set; }
    public string? ApiKey { get; set; }
    public string? Model { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime UpdatedOnUtc { get; set; }

    public static OpenAiCredentialDto From(OpenAiCredential e) => new()
    {
        Id = e.Id, Name = e.Name, Active = e.Active, IsProduction = e.IsProduction,
        BaseUrl = e.BaseUrl, ApiKey = e.ApiKey, Model = e.Model,
        CreatedOnUtc = e.CreatedOnUtc, UpdatedOnUtc = e.UpdatedOnUtc,
    };
}

public record ListOpenAiCredentialsQuery : IRequest<IReadOnlyList<IntegrationCredentialListItemDto>>;

public class ListOpenAiCredentialsQueryHandler
    : IRequestHandler<ListOpenAiCredentialsQuery, IReadOnlyList<IntegrationCredentialListItemDto>>
{
    private readonly IApplicationDbContext _db;
    public ListOpenAiCredentialsQueryHandler(IApplicationDbContext db) => _db = db;
    public Task<IReadOnlyList<IntegrationCredentialListItemDto>> Handle(ListOpenAiCredentialsQuery request, CancellationToken ct)
        => IntegrationCredentialSupport.ListAsync(_db.OpenAiCredentials, ct, c => c.BaseUrl);
}

public record GetOpenAiCredentialQuery(Guid Id) : IRequest<OpenAiCredentialDto>;

public class GetOpenAiCredentialQueryHandler : IRequestHandler<GetOpenAiCredentialQuery, OpenAiCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public GetOpenAiCredentialQueryHandler(IApplicationDbContext db) => _db = db;
    public async Task<OpenAiCredentialDto> Handle(GetOpenAiCredentialQuery request, CancellationToken ct)
        => OpenAiCredentialDto.From(await IntegrationCredentialSupport.GetAsync(_db.OpenAiCredentials, request.Id, ct));
}

public record SaveOpenAiCredentialCommand(
    Guid? Id, string Name, bool Active, bool IsProduction,
    string? BaseUrl, string? ApiKey, string? Model) : IRequest<OpenAiCredentialDto>;

public class SaveOpenAiCredentialCommandValidator : AbstractValidator<SaveOpenAiCredentialCommand>
{
    public SaveOpenAiCredentialCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BaseUrl).MaximumLength(500)
            .Must(u => string.IsNullOrWhiteSpace(u) || IntegrationCredentialSupport.BeAnAbsoluteHttpUrl(u))
            .WithMessage("Base URL must be an absolute http(s) URL, e.g. https://api.openai.com/v1");
        RuleFor(x => x.ApiKey).NotEmpty();
        RuleFor(x => x.Model).MaximumLength(100);
    }
}

public class SaveOpenAiCredentialCommandHandler : IRequestHandler<SaveOpenAiCredentialCommand, OpenAiCredentialDto>
{
    private readonly IApplicationDbContext _db;
    public SaveOpenAiCredentialCommandHandler(IApplicationDbContext db) => _db = db;
    public async Task<OpenAiCredentialDto> Handle(SaveOpenAiCredentialCommand request, CancellationToken ct)
    {
        var e = await IntegrationCredentialSupport.UpsertAsync(_db.OpenAiCredentials, request.Id, request.Name, request.Active, request.IsProduction, ct);
        e.BaseUrl = IntegrationCredentialSupport.Norm(request.BaseUrl);
        e.ApiKey = IntegrationCredentialSupport.Norm(request.ApiKey);
        e.Model = IntegrationCredentialSupport.Norm(request.Model);
        await _db.SaveChangesAsync(ct);
        return OpenAiCredentialDto.From(e);
    }
}

public record DeleteOpenAiCredentialCommand(Guid Id) : IRequest;

public class DeleteOpenAiCredentialCommandHandler : IRequestHandler<DeleteOpenAiCredentialCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteOpenAiCredentialCommandHandler(IApplicationDbContext db) => _db = db;
    public Task Handle(DeleteOpenAiCredentialCommand request, CancellationToken ct)
        => IntegrationCredentialSupport.DeleteAsync(_db.OpenAiCredentials, _db, request.Id, ct);
}
