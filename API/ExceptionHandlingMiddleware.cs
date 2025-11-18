using Domain;
using Microsoft.Extensions.Localization;
using Artasoft.Utils.Api;
using Artasoft.Utils.Domain;

namespace API
{
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IStringLocalizer<SharedResources> _localizer;
        private readonly IStringLocalizer<Domain.SharedResources> _domainLocalizer;

        public ExceptionHandlingMiddleware(RequestDelegate next, IStringLocalizer<SharedResources> localizer, IStringLocalizer<Domain.SharedResources> domainLocalizer)
        {
            _next = next;
            _localizer = localizer;
            _domainLocalizer = domainLocalizer;
        }

        public async Task Invoke(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (DomainException ex)
            {
                var exceptionTypeName = ex.GetType().Name;
                string localizedMessage;
                if (ex.LocalizedMessageResolver != null)
                {
                    localizedMessage = ex.GetLocalizedMessageOrDefault(_domainLocalizer);
                }
                else
                {
                    try
                    {
                        var lookup = _localizer[exceptionTypeName];
                        if (lookup.ResourceNotFound || string.IsNullOrWhiteSpace(lookup.Value))
                        {
                            localizedMessage = exceptionTypeName;
                        }
                        else
                        {
                            if (ex.Params != null && ex.Params.Length > 0)
                            {
                                localizedMessage = _localizer[exceptionTypeName, ex.Params].Value;
                            }
                            else
                            {
                                localizedMessage = lookup.Value;
                            }
                        }
                    }
                    catch
                    {
                        localizedMessage = exceptionTypeName;
                    }
                }

                // Determine status via marker interfaces
                var statusCode = ex switch
                {
                    IConflictException => StatusCodes.Status409Conflict,
                    IBadRequestException => StatusCodes.Status400BadRequest,
                    INotFoundException => StatusCodes.Status404NotFound,
                    IUnprocessableException => StatusCodes.Status422UnprocessableEntity,
                    IConcurrencyException => StatusCodes.Status409Conflict, // or 412 if using ETags
                    IForbiddenException => StatusCodes.Status403Forbidden,
                    IGoneException => StatusCodes.Status410Gone,
                    _ => StatusCodes.Status400BadRequest
                };

                // Field is known only for name-duplicate conflicts
                string? field = ex is IConflictException ? "name" : null;

                context.Response.StatusCode = statusCode;
                var response = new ApiResponse<object>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError
                    {
                        Code = exceptionTypeName,
                        Message = localizedMessage,
                        Field = field
                    },
                    Meta = new ApiMeta
                    {
                        Timestamp = DateTime.UtcNow.ToString("o"),
                        RequestId = context.TraceIdentifier
                    }
                };

                await context.Response.WriteAsJsonAsync(response);
            }
            catch (Artasoft.Utils.Application.ApplicationException ex)
            {
                var exceptionTypeName = ex.GetType().Name;
                string localizedMessage;
                try
                {
                    // Use Application-level localizer for application exceptions
                    var appLocalizer = context.RequestServices.GetRequiredService<IStringLocalizer<Application.SharedResources>>();
                    var resolved = ex.GetLocalizedMessageOrDefault(appLocalizer);
                    localizedMessage = string.IsNullOrWhiteSpace(resolved) ? exceptionTypeName : resolved;
                }
                catch
                {
                    localizedMessage = exceptionTypeName;
                }

                var statusCode = ex switch
                {
                    Artasoft.Utils.Domain.IConflictException => StatusCodes.Status409Conflict,
                    Artasoft.Utils.Domain.IBadRequestException => StatusCodes.Status400BadRequest,
                    Artasoft.Utils.Domain.INotFoundException => StatusCodes.Status404NotFound,
                    Artasoft.Utils.Domain.IUnprocessableException => StatusCodes.Status422UnprocessableEntity,
                    Artasoft.Utils.Domain.IConcurrencyException => StatusCodes.Status409Conflict,
                    Artasoft.Utils.Domain.IForbiddenException => StatusCodes.Status403Forbidden,
                    Artasoft.Utils.Domain.IGoneException => StatusCodes.Status410Gone,
                    _ => StatusCodes.Status400BadRequest
                };

                context.Response.StatusCode = statusCode;
                var response = new ApiResponse<object>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError
                    {
                        Code = exceptionTypeName,
                        Message = localizedMessage,
                        Field = null
                    },
                    Meta = new ApiMeta
                    {
                        Timestamp = DateTime.UtcNow.ToString("o"),
                        RequestId = context.TraceIdentifier
                    }
                };

                await context.Response.WriteAsJsonAsync(response);
            }
            catch (Exception ex)
            {
                try { Console.Error.WriteLine(ex.ToString()); } catch {}
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                var response = new ApiResponse<object>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError
                    {
                        Code = "InternalServerError",
                        Message = _localizer["UnexpectedError"],
                        Details = new List<string> { ex.ToString() }
                    },
                    Meta = new ApiMeta
                    {
                        Timestamp = DateTime.UtcNow.ToString("o"),
                        RequestId = context.TraceIdentifier
                    }
                };
                await context.Response.WriteAsJsonAsync(response);
            }
        }
    }

}
