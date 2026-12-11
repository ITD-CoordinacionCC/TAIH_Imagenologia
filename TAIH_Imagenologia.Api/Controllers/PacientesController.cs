using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAIH_Imagenologia.Application.Pacientes;
using TAIH_Imagenologia.Api.Security;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Authorize(Policy = ImgAuthorizationPolicies.Personal)]
[Route("api/pacientes")]
public sealed class PacientesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var pacientes = await sender.Send(new ListarPacientesReferenciaQuery(), cancellationToken);
        return Ok(new
        {
            data = pacientes.Select(paciente => new
            {
                type = "pacienteReferencia",
                attributes = new
                {
                    pacienteUuid = paciente.PacienteUuid,
                    numeroExpediente = paciente.NumeroExpediente,
                    nombreCompleto = paciente.NombreCompleto
                }
            })
        });
    }
}
