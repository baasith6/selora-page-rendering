using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Selora.Core.DTOs;
using Selora.Core.Interfaces;

namespace Selora.Api.Controllers;

[ApiController]
[Route("api/admin/shops/{shopId:guid}/deployments")]
[Authorize]
public class DeploymentsController : ControllerBase
{
    private readonly IDeploymentService _deployments;

    public DeploymentsController(IDeploymentService deployments)
    {
        _deployments = deployments;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DeploymentDto>>> GetAll(Guid shopId, CancellationToken cancellationToken)
    {
        var items = await _deployments.GetByShopAsync(shopId, cancellationToken);
        return Ok(items);
    }

    [HttpGet("preview-url")]
    public async Task<ActionResult<PreviewUrlResponse>> GetPreviewUrl(Guid shopId, CancellationToken cancellationToken)
    {
        var result = await _deployments.GetPreviewUrlAsync(shopId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("generate-preview")]
    public async Task<ActionResult<DeploymentDto>> GeneratePreview(Guid shopId, CancellationToken cancellationToken)
    {
        try
        {
            var deployment = await _deployments.StartPreviewGenerationAsync(shopId, cancellationToken);
            return Accepted(deployment);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }

    [HttpPost("{deploymentId:guid}/approve")]
    public async Task<ActionResult<DeploymentDto>> Approve(
        Guid shopId,
        Guid deploymentId,
        CancellationToken cancellationToken)
    {
        try
        {
            var deployment = await _deployments.ApproveAsync(shopId, deploymentId, cancellationToken);
            return deployment is null ? NotFound() : Ok(deployment);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }

    [HttpPost("{deploymentId:guid}/publish")]
    public async Task<ActionResult<DeploymentDto>> Publish(
        Guid shopId,
        Guid deploymentId,
        CancellationToken cancellationToken)
    {
        try
        {
            var deployment = await _deployments.PublishAsync(shopId, deploymentId, cancellationToken);
            return deployment is null ? NotFound() : Accepted(deployment);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }

    [HttpPost("{deploymentId:guid}/rollback")]
    public async Task<ActionResult<DeploymentDto>> Rollback(
        Guid shopId,
        Guid deploymentId,
        CancellationToken cancellationToken)
    {
        try
        {
            var deployment = await _deployments.RollbackAsync(shopId, deploymentId, cancellationToken);
            return deployment is null ? NotFound() : Accepted(deployment);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse(ex.Message));
        }
    }
}
