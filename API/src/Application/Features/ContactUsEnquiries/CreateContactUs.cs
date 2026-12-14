using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.ContactUsEnquiries;

/// <summary>Stores a storefront Contact Us submission and emails staff (Settings → Global → Contact To Email Address).</summary>
public record CreateContactUsCommand(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string? Comments) : IRequest<ContactUsDto>;

public class CreateContactUsCommandHandler : IRequestHandler<CreateContactUsCommand, ContactUsDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISpamFilter _spam;
    private readonly ISystemSettingsService _systemSettings;
    private readonly IEmailEnqueuer _emails;

    public CreateContactUsCommandHandler(IApplicationDbContext db, ISpamFilter spam, ISystemSettingsService systemSettings, IEmailEnqueuer emails)
    {
        _db = db;
        _spam = spam;
        _systemSettings = systemSettings;
        _emails = emails;
    }

    public async Task<ContactUsDto> Handle(CreateContactUsCommand request, CancellationToken cancellationToken)
    {
        // Spam filter (Tools → Spam Filter) runs before anything is written.
        await _spam.EnsureNotSpamAsync(new SpamCheckRequest(
            "contact-us", request.Email, $"{request.FirstName} {request.LastName}".Trim(), request.Comments,
            new Dictionary<string, string?>
            {
                ["firstName"] = request.FirstName, ["lastName"] = request.LastName, ["email"] = request.Email,
                ["phoneNumber"] = request.PhoneNumber, ["comments"] = request.Comments,
            }), cancellationToken);

        //if (await _db.ContactUsEnquiries.AnyAsync(f => f.Email == request.Email, cancellationToken))
        //    throw new ConflictException($"Email '{request.Email}' already exists. Please try another one.");

        var entity = new ContactUs
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email,
            PhoneNumber = request.PhoneNumber, 
            Comments = request.Comments
        };

        _db.ContactUsEnquiries.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        await NotifyStaffAsync(entity, cancellationToken);
        return ContactUsDto.From(entity);
    }

    // PHP contactPost: "New Contact Form Submitted" to Settings → Global → Contact To Email Address.
    private async Task NotifyStaffAsync(ContactUs c, CancellationToken ct)
    {
        var staff = await SystemSettings.GlobalContact.StaffRecipientsAsync(_systemSettings, _db, ct);
        if (staff.Emails.Count == 0) return;

        static string enc(string? s) => System.Net.WebUtility.HtmlEncode(s ?? string.Empty);
        var body =
            "<p>A new contact form was submitted on the website.</p>" +
            $"<p><strong>Name:</strong> {enc($"{c.FirstName} {c.LastName}".Trim())}<br>" +
            $"<strong>Email:</strong> {enc(c.Email)}<br>" +
            $"<strong>Phone:</strong> {enc(c.PhoneNumber)}</p>" +
            $"<p><strong>Comments:</strong><br>{enc(c.Comments).Replace("\n", "<br>")}</p>";
        foreach (var to in staff.Emails)
            await _emails.EnqueueAsync(new EmailEnvelope("contact-us.submitted", to, staff.Name,
                "New Contact Form Submitted", body, NotificationCategory.Transactional, IsHtml: true,
                ReplyToEmail: c.Email, RelatedEntityId: c.Id), ct);
    }
}
