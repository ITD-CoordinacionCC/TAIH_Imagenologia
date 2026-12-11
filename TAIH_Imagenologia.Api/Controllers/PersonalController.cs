using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAIH_Imagenologia.Application.Personal;
using TAIH_Imagenologia.Api.Security;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Authorize(Policy = ImgAuthorizationPolicies.Personal)]
[Route("api/personal")]
public sealed class PersonalController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var personal = await sender.Send(new ListarPersonalReferenciaQuery(), cancellationToken);
        return Ok(new
        {
            data = personal.Select(persona => new
            {
                type = "personalReferencia",
                attributes = new
                {
                    personalUuid = persona.PersonalUuid,
                    nombreCompleto = persona.NombreCompleto
                }
            })
        });
    }
}
