using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.Controllers;

namespace SGAT.Tests.Factus;

public sealed class FacturaMvcTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReintentoMuestraResultadoYVuelveAlDetalle(bool error)
    {
        var servicio = new Mock<IFacturaService>();
        var contexto = new DefaultHttpContext();
        using var cts = new CancellationTokenSource();
        contexto.RequestAborted = cts.Token;
        var llamada = servicio.Setup(s => s.ReintentarFacturaElectronicaAsync(7, cts.Token));
        if (error) llamada.ThrowsAsync(new InvalidOperationException("Factura validada"));
        else llamada.ReturnsAsync(new FacturaDto());
        var controller = new FacturasController(servicio.Object)
        {
            ControllerContext = new() { HttpContext = contexto },
            TempData = new TempDataDictionary(contexto, Mock.Of<ITempDataProvider>())
        };
        var resultado = Assert.IsType<RedirectToActionResult>(await controller.ReintentarFactus(7));
        Assert.Equal("Details", resultado.ActionName);
        Assert.Equal(7, resultado.RouteValues!["id"]);
        Assert.True(controller.TempData.ContainsKey(error ? "Error" : "Success"));
        servicio.Verify(s => s.ReintentarFacturaElectronicaAsync(7, cts.Token), Times.Once);
    }
}
