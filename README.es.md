# Comunicación Externa usando HttpClient ⚡

Al trabajar con servicios externos o dentro de una arquitectura de microservicios, la comunicación efectiva a través de llamadas HTTP es primordial. Este README lo guía a través del uso de la clase C# `HttpClient`, comenzando con errores comunes y llevando a las mejores prácticas, incluyendo patrones resilientes, mejoras en el registro y el uso de `IHttpClientFactory` junto con Polly.

## Errores Comunes en el Uso de HttpClient

La clase proporcionada `PersonService` demuestra errores comunes en el uso de `HttpClient`, como la gestión inadecuada del ciclo de vida, la ausencia de manejo de excepciones y la información de configuración repetida. El código refactorizado muestra la importancia de la inyección de dependencias, el manejo adecuado de excepciones y la centralización de la configuración.

```csharp
public class PersonService : IPersonService
{
    public async Task<ExternalResponse<GetPersonResponse>> GetName(string name)
    {
        HttpClient client = new();
        client.BaseAddress = new Uri("https://api.genderize.io");
        var response = await client.GetAsync($"/?name={name}");
        if (response.IsSuccessStatusCode)
        {
            // Deserialize and return the object
            return ExternalResponse<GetPersonResponse>.SuccessResponse(await ResultService.ToResult<GetPersonResponse>(response));
        }
        else
        {
            return ExternalResponse<GetPersonResponse>.ErrorResponse();
        }
    }

    public async Task<ExternalResponse<GetPersonResponse>> GetLastName(string lastname)
    {
        HttpClient client = new();
        client.BaseAddress = new Uri("https://api.genderize.io");
        var response = await client.GetAsync($"/?lastname={lastname}");
        if (response.IsSuccessStatusCode)
        {
            // Deserialize and return the object
            return ExternalResponse<GetPersonResponse>.SuccessResponse(await ResultService.ToResult<GetPersonResponse>(response));
        }
        else
        {
            return ExternalResponse<GetPersonResponse>.ErrorResponse();
        }
    }
}
```

### En este caso, notamos varios detalles:

* El ciclo de vida del HttpClient no se gestiona; crear instancias de la clase en cada método puede llevar a problemas de rendimiento debido a la falta de reutilización de conexiones. Se puede reutilizar a través de la inyección de dependencias.
* No hay manejo de excepciones en el código.
* IDisposable no está implementado, lo cual se genera automáticamente usando inyección de dependencias o usando el bloque using.
* El manejo de configuración repite la información de la URL del servicio externo.

## Usando HttpClientFactory

Utilizar `IHttpClientFactory` ayuda a gestionar instancias de `HttpClient` eficientemente creando una instancia singleton y manejando configuraciones. Esta sección enfatiza los beneficios de reutilizar instancias, configurar tiempos de espera y usar clientes con nombre para una mejor mantenibilidad.

```csharp
    var externalUrl = configuration.GetSection("ExternalService:BaseURL").Value ?? throw new NullReferenceException();
    services.AddHttpClient($"{HttpConstants.ClientName}", client =>
    {
    client.BaseAddress = new Uri(externalUrl);
    client.Timeout = TimeSpan.FromSeconds(15);
    });
```


Aquí, definimos la instancia de HttpClient con un nombre o "clave" (uso con nombre) que usaremos en todos los servicios a través del método CreateClient().

Ya hemos configurado la BaseAddress (en este caso, la leemos de un archivo de configuración), pero además, hemos definido un tiempo de espera de 15 segundos (¡lo cual debería ser mucho menos!). Se pueden aplicar otras configuraciones según el caso y los requisitos específicos.


```csharp
public class PersonService(IHttpClientFactory httpClientFactory) : IPersonService
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;

        public async Task<ExternalResponse<GetPersonResponse>> Get(string name)
        {
            try
            {
                using var response = await _httpClientFactory.CreateClient(HttpConstants.ClientName).GetAsync(PersonRoutes.Get(name));
                if (response.IsSuccessStatusCode)
                {
                    return ExternalResponse<GetPersonResponse>.SuccessResponse(await ResultService.ToResult<GetPersonResponse>(response));

                }
                else
                {
                    return ExternalResponse<GetPersonResponse>.ErrorResponse();
                }

            }
            catch (TaskCanceledException)
            {
                return ExternalResponse<GetPersonResponse>.Timeout();
            }
            catch (Exception)
            {
                return ExternalResponse<GetPersonResponse>.ExceptionError();
            }
        }
    }
```

Personalmente, también prefiero almacenar las rutas después de la URL base en otra clase (por ejemplo, "PersonRoutes") para evitar errores de escritura. Además, uso métodos estáticos para establecer una variable dentro de la ruta URL.

Es importante no olvidar el manejo de excepciones y su registro correspondiente. En este caso, lo manejo dentro del método y proporciono una respuesta sin detalles de error.

## Modificando Registros de Comunicación HTTP

En el caso donde necesitamos registrar cada solicitud HTTP a un servicio externo, casi siempre obtenemos los siguientes 4 registros como salida:

```
info: System.Net.Http.HttpClient.my-client.LogicalHandler[100]
      Start processing HTTP request GET https://api.genderize.io/?name=daniel

info: System.Net.Http.HttpClient.my-client.ClientHandler[100]
      Sending HTTP request GET https://api.genderize.io/?name=daniel

info: System.Net.Http.HttpClient.my-client.ClientHandler[101]
      Received HTTP response headers after 0.2839ms - 200

info: System.Net.Http.HttpClient.my-client.LogicalHandler[101]
      End processing HTTP request after 5.3191ms - 200
```

Personalmente, prefiero ver dos registros, guardando los detalles más importantes de la solicitud y respuesta para una mejor visualización en caso de ser necesario.

```
=== External Request ===
method = GET
uri = https://api.genderize.io/?name=Daniel
-- headers
```

```
=== External Response ===
uri = https://api.genderize.io/?name=Daniel
method = GET
status = OK
-- headers
header = traceparent    value = System.String[]
-- body
body = {"count":1725175,"name":"Daniel","gender":"male","probability":1.0}
```

¿Cómo logramos esto? Añadiendo un "LoggerHandler" a nuestro HttpClient en la configuración que acabamos de discutir:

```csharp
services.AddTransient<HttpLoggerHandler>();
var externalUrl = configuration.GetSection("ExternalService:BaseURL").Value ?? throw new NullReferenceException();
            services.AddHttpClient($"{HttpConstants.ClientName}", client =>
            {
                client.BaseAddress = new Uri(externalUrl);
                client.Timeout = TimeSpan.FromSeconds(15);
            }).AddHttpMessageHandler<HttpLoggerHandler>();
```

He hecho lo mismo pero para la API de ejemplo, añadiendo un `HttpLoggerMiddleware` en la clase `Program.cs`, manteniendo la misma estructura en el almacenamiento de registros.


## Añadiendo Resiliencia a Nuestra Comunicación

Al acceder a recursos externos desde nuestro código, especialmente cuando hay una conexión de red involucrada, es muy probable enfrentar situaciones adversas. Esto implica que nuestro sistema puede experimentar fallos no necesariamente porque el servicio llamado no esté funcionando correctamente, sino simplemente debido a problemas de conectividad. Estas eventualidades pueden tener consecuencias significativas para nuestros sistemas si no se manejan con precaución.

En este contexto, se destaca la importancia del patrón de resiliencia en un sistema .NET. Este enfoque se centra en diseñar sistemas capaces de resistir y recuperarse de fallos, proporcionando mecanismos robustos para manejar problemas de conectividad, errores de red u otros contratiempos. La resiliencia se convierte en un aspecto fundamental para asegurar la estabilidad y disponibilidad del sistema, incluso en condiciones adversas. Implementar estrategias como el manejo adecuado de excepciones, redundancia en la comunicación y la capacidad de reintentar son prácticas esenciales dentro del patrón de resiliencia para fortalecer la fiabilidad de las aplicaciones en entornos distribuidos.

## Polly

¿Cómo aplicaremos el patrón de resiliencia en nuestro proyecto .NET? Usaremos Polly, que nos ayudará a detectar errores y crear estrategias para lidiar con ellos.

Se pueden configurar muchas cosas; en este caso, implementé algo sencillo: una política de reintento (2 veces, con un intervalo de 1 segundo entre cada uno), que luego podemos añadir a nuestra instancia de `HttpClient`.


```csharp
services.AddTransient<HttpLoggerHandler>();
var retryPolicy = HttpPolicyExtensions.HandleTransientHttpError()
		                .WaitAndRetry(2, retryAttempt => TimeSpan.FromSeconds(1));
var externalUrl = configuration.GetSection("ExternalService:BaseURL").Value ?? throw new NullReferenceException();
services.AddHttpClient($"{HttpConstants.ClientName}", client =>
	{
		client.BaseAddress = new Uri(externalUrl);
		client.Timeout = TimeSpan.FromSeconds(15);
	}).AddHttpMessageHandler<HttpLoggerHandler>().AddPolicyHandler((IAsyncPolicy<HttpResponseMessage>)retryPolicy);
```



## Bibliografía e Información

- [HttpClient](https://learn.microsoft.com/es-es/dotnet/api/system.net.http.httpclient?view=net-8.0)
- [IHttpClientFactory](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/implement-resilient-applications/use-httpclientfactory-to-implement-resilient-http-requests)
- [HttpMessageHandler](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpmessagehandler?view=net-8.0)
- [Polly](https://www.pollydocs.org/)
