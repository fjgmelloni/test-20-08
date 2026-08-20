using Flowa.Orders.Application;
using Microsoft.AspNetCore.Mvc;
namespace OrderAccumulator.Api.Controllers;
[ApiController, Route("api/exposures")]
public sealed class ExposuresController(IOrderRepository repository) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<ExposureDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ExposureDto>>> Get(CancellationToken cancellationToken) => Ok(await repository.GetExposuresAsync(cancellationToken));
}
