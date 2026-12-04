using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    [HttpGet]
    public IActionResult GetPayments()
    {
        return Ok("Lista de pagamentos");
    }

    [HttpGet("{id}")]
    public IActionResult GetPayment(Guid id)
    {
        return Ok($"Pagamento {id}");
    }

    [HttpPost]
    public IActionResult CreatePayment()
    {
        return Created();
    }
}