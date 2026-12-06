using System.Globalization;
using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;
using ClaimsPlatform.Api.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.Features;

namespace ClaimsPlatform.Api.Endpoints;

public static class ClaimEvidenceLimits
{
    public const int MaximumFilesPerClaim = 5;
    public const long MaximumFileSizeBytes = 25L * 1024 * 1024;
    public const long MaximumRequestSizeBytes = 126L * 1024 * 1024;
}

public static class ClaimantEndpoints
{
    public static IEndpointRouteBuilder MapClaimantEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Claimant");

        group.MapPost("/claims", SubmitClaimAsync)
            .WithName("SubmitClaim")
            .Produces<ClaimDetail>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/claims/with-evidence", SubmitClaimWithEvidenceAsync)
            .WithName("SubmitClaimWithEvidence")
            .WithSummary("Submit a claim with optional evidence files")
            .WithDescription(
                "Multipart fields: claimantId, marketCode, type, incidentDate, description, estimatedLiability, and optional repeated evidence files. Any file type is accepted, up to 25 MB per file and 5 files per claim.")
            .Accepts<SubmitClaimWithEvidenceForm>("multipart/form-data")
            .Produces<ClaimDetail>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/claims/{claimId:guid}", GetClaimAsync)
            .WithName("GetClaim")
            .Produces<ClaimDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/claims/{claimId:guid}/evidence/{evidenceId:guid}", DownloadEvidenceAsync)
            .WithName("DownloadClaimEvidence")
            .WithSummary("Download evidence attached to a claim")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/claimants/{claimantId:guid}/claims", ListClaimantClaimsAsync)
            .WithName("ListClaimantClaims")
            .Produces<IReadOnlyList<ClaimSummary>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/claims/{claimId:guid}/information-responses", ProvideInformationAsync)
            .WithName("ProvideInformation")
            .Produces<ClaimDetail>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost(
                "/claims/{claimId:guid}/information-responses/with-evidence",
                ProvideInformationWithEvidenceAsync)
            .WithName("ProvideInformationWithEvidence")
            .WithSummary("Reply to an information request with optional evidence files")
            .WithDescription(
                "Multipart fields: claimantId, informationRequestId, response, and optional repeated evidence files. Any file type is accepted, up to 25 MB per file and 5 files per claim.")
            .Accepts<ProvideInformationWithEvidenceForm>("multipart/form-data")
            .Produces<ClaimDetail>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> SubmitClaimWithEvidenceAsync(
        HttpRequest request,
        ClaimsDbContext db,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status415UnsupportedMediaType,
                "Unsupported media type",
                "Submit evidence using multipart form data.");
        }

        ConfigureEvidenceRequestLimit(request.HttpContext);
        var form = await request.ReadFormAsync(cancellationToken);
        if (!TryReadClaimRequest(form, out var claimRequest))
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status400BadRequest,
                "Invalid claim form",
                "Provide valid claimantId, marketCode, type, incidentDate, description and estimatedLiability fields.");
        }

        var claimant = await db.Claimants
            .SingleOrDefaultAsync(x => x.Id == claimRequest.ClaimantId, cancellationToken);

        if (claimant is null)
        {
            return ClaimEndpointHelpers.Problem(StatusCodes.Status404NotFound, "Claimant not found",
                "No claimant exists with that id.");
        }

        var claim = Claim.Create(
            claimant,
            claimRequest.MarketCode,
            claimRequest.Type,
            claimRequest.IncidentDate,
            claimRequest.Description,
            claimRequest.EstimatedLiability);

        var upload = await AddEvidenceAsync(
            form.Files,
            claim,
            claimant.Name,
            informationRequestId: null,
            cancellationToken);
        if (upload.Error is not null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status400BadRequest,
                "Invalid evidence",
                upload.Error);
        }

        db.Claims.Add(claim);
        db.ClaimEvidenceFiles.AddRange(upload.Files);
        db.Outbox.Add(ClaimEvents.Submitted(claim));
        await db.SaveChangesAsync(cancellationToken);
        hub.Publish(claim.Id);

        return Results.Created($"/api/claims/{claim.Id}", claim.ToDetail());
    }

    private static async Task<IResult> ProvideInformationWithEvidenceAsync(
        Guid claimId,
        HttpRequest request,
        ClaimsDbContext db,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status415UnsupportedMediaType,
                "Unsupported media type",
                "Provide information and evidence using multipart form data.");
        }

        ConfigureEvidenceRequestLimit(request.HttpContext);
        var form = await request.ReadFormAsync(cancellationToken);
        if (!Guid.TryParse(form["claimantId"], out var claimantId) ||
            !Guid.TryParse(form["informationRequestId"], out var informationRequestId) ||
            string.IsNullOrWhiteSpace(form["response"]))
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status400BadRequest,
                "Invalid response form",
                "Provide valid claimantId, informationRequestId and response fields.");
        }

        var claim = await ClaimEndpointHelpers.LoadClaimAsync(db, claimId, cancellationToken);
        if (claim is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound,
                "Claim not found",
                "No claim exists with that id.");
        }

        var claimant = await db.Claimants
            .SingleOrDefaultAsync(x => x.Id == claimantId, cancellationToken);
        if (claimant is null)
        {
            return ClaimEndpointHelpers.Problem(StatusCodes.Status404NotFound, "Claimant not found",
                "No claimant exists with that id.");
        }

        var upload = await AddEvidenceAsync(
            form.Files,
            claim,
            claimant.Name,
            informationRequestId,
            cancellationToken);
        if (upload.Error is not null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status400BadRequest,
                "Invalid evidence",
                upload.Error);
        }

        claim.ProvideInformation(claimant, informationRequestId, form["response"]!);
        db.Outbox.Add(ClaimEvents.InformationProvided(claim, informationRequestId));
        db.ClaimEvidenceFiles.AddRange(upload.Files);
        await db.SaveChangesAsync(cancellationToken);
        hub.Publish(claim.Id);

        return Results.Ok(claim.ToDetail());
    }

    private static async Task<IResult> SubmitClaimAsync(
        SubmitClaimRequest request,
        ClaimsDbContext db,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        var claimant = await db.Claimants
            .SingleOrDefaultAsync(x => x.Id == request.ClaimantId, cancellationToken);

        if (claimant is null)
        {
            return ClaimEndpointHelpers.Problem(StatusCodes.Status404NotFound, "Claimant not found",
                "No claimant exists with that id.");
        }

        var claim = Claim.Create(
            claimant,
            request.MarketCode,
            request.Type,
            request.IncidentDate,
            request.Description,
            request.EstimatedLiability);

        db.Claims.Add(claim);
        db.Outbox.Add(ClaimEvents.Submitted(claim));
        await db.SaveChangesAsync(cancellationToken);
        hub.Publish(claim.Id);

        return Results.Created($"/api/claims/{claim.Id}", claim.ToDetail());
    }

    private static async Task<IResult> GetClaimAsync(
        Guid claimId,
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        var claim = await ClaimEndpointHelpers.LoadClaimAsync(db, claimId, cancellationToken);

        return claim is null
            ? ClaimEndpointHelpers.Problem(StatusCodes.Status404NotFound, "Claim not found", "No claim exists with that id.")
            : Results.Ok(claim.ToDetail());
    }

    private static async Task<IResult> DownloadEvidenceAsync(
        Guid claimId,
        Guid evidenceId,
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        var evidence = await (
                from metadata in db.ClaimEvidence.AsNoTracking()
                join file in db.ClaimEvidenceFiles.AsNoTracking() on metadata.Id equals file.Id
                where metadata.ClaimId == claimId && metadata.Id == evidenceId
                select new { metadata.FileName, file.Content })
            .SingleOrDefaultAsync(cancellationToken);

        return evidence is null
            ? ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound,
                "Evidence not found",
                "No evidence file exists with that id for this claim.")
            : Results.File(
                evidence.Content,
                "application/octet-stream",
                fileDownloadName: evidence.FileName);
    }

    private static async Task<IResult> ListClaimantClaimsAsync(
        Guid claimantId,
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        var exists = await db.Claimants.AnyAsync(x => x.Id == claimantId, cancellationToken);
        if (!exists)
        {
            return ClaimEndpointHelpers.Problem(StatusCodes.Status404NotFound, "Claimant not found",
                "No claimant exists with that id.");
        }

        var claims = await db.Claims
            .AsNoTracking()
            .Include(claim => claim.Claimant)
            .Include(claim => claim.AssignedOfficer)
            .Where(claim => claim.ClaimantId == claimantId)
            .OrderByDescending(claim => claim.ReportedAt)
            .ToListAsync(cancellationToken);

        return Results.Ok(claims.Select(claim => claim.ToSummary()).ToList());
    }

    private static async Task<IResult> ProvideInformationAsync(
        Guid claimId,
        ProvideInformationBody body,
        ClaimsDbContext db,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        var claim = await ClaimEndpointHelpers.LoadClaimAsync(db, claimId, cancellationToken);
        if (claim is null)
        {
            return ClaimEndpointHelpers.Problem(StatusCodes.Status404NotFound, "Claim not found", "No claim exists with that id.");
        }

        var claimant = await db.Claimants
            .SingleOrDefaultAsync(x => x.Id == body.ClaimantId, cancellationToken);

        if (claimant is null)
        {
            return ClaimEndpointHelpers.Problem(StatusCodes.Status404NotFound, "Claimant not found",
                "No claimant exists with that id.");
        }

        claim.ProvideInformation(claimant, body.InformationRequestId, body.Response);
        db.Outbox.Add(ClaimEvents.InformationProvided(claim, body.InformationRequestId));
        await db.SaveChangesAsync(cancellationToken);
        hub.Publish(claim.Id);

        return Results.Ok(claim.ToDetail());
    }

    private static bool TryReadClaimRequest(IFormCollection form, out SubmitClaimRequest claimRequest)
    {
        claimRequest = null!;
        if (!Guid.TryParse(form["claimantId"], out var claimantId) ||
            !Enum.TryParse<ClaimType>(form["type"], ignoreCase: true, out var type) ||
            !Enum.IsDefined(type) ||
            !DateOnly.TryParseExact(
                form["incidentDate"],
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var incidentDate) ||
            !decimal.TryParse(
                form["estimatedLiability"],
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var estimatedLiability) ||
            string.IsNullOrWhiteSpace(form["marketCode"]) ||
            string.IsNullOrWhiteSpace(form["description"]))
        {
            return false;
        }

        claimRequest = new SubmitClaimRequest(
            claimantId,
            form["marketCode"].ToString(),
            type,
            incidentDate,
            form["description"].ToString(),
            estimatedLiability);
        return true;
    }

    private static void ConfigureEvidenceRequestLimit(HttpContext context)
    {
        var feature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (feature is { IsReadOnly: false })
        {
            feature.MaxRequestBodySize = ClaimEvidenceLimits.MaximumRequestSizeBytes;
        }
    }

    private static async Task<(string? Error, IReadOnlyList<ClaimEvidenceFile> Files)> AddEvidenceAsync(
        IFormFileCollection files,
        Claim claim,
        string uploadedBy,
        Guid? informationRequestId,
        CancellationToken cancellationToken)
    {
        if (claim.Evidence.Count + files.Count > ClaimEvidenceLimits.MaximumFilesPerClaim)
        {
            return (
                $"A claim can have at most {ClaimEvidenceLimits.MaximumFilesPerClaim} evidence files.",
                []);
        }

        var evidenceFiles = new List<ClaimEvidenceFile>();
        foreach (var file in files)
        {
            if (file.Length is <= 0 or > ClaimEvidenceLimits.MaximumFileSizeBytes)
            {
                return (
                    $"Each evidence file must be between 1 byte and {ClaimEvidenceLimits.MaximumFileSizeBytes / (1024 * 1024)} MB.",
                    []);
            }

            var fileName = Path.GetFileName(file.FileName.Replace('\\', '/')).Trim();
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255)
            {
                return ("Evidence filenames must be between 1 and 255 characters.", []);
            }

            await using var stream = new MemoryStream((int)file.Length);
            await file.CopyToAsync(stream, cancellationToken);
            var content = stream.ToArray();

            claim.Evidence.Add(new ClaimEvidence
            {
                Id = Guid.NewGuid(),
                ClaimId = claim.Id,
                InformationRequestId = informationRequestId,
                FileName = fileName,
                Length = content.LongLength,
                UploadedBy = uploadedBy,
                UploadedAt = DateTimeOffset.UtcNow
            });

            evidenceFiles.Add(new ClaimEvidenceFile
            {
                Id = claim.Evidence[^1].Id,
                Content = content
            });
        }

        return (null, evidenceFiles);
    }
}
