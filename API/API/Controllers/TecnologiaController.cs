using API.Applications.Services.TecnologiaServices;
using API.DTOs.TecnologiaDto;
using API.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TecnologiaController : ControllerBase
    {
        private readonly TecnologiaService _service;

        public TecnologiaController(TecnologiaService service)
        {
            _service = service;
        }
    }
}