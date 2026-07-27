using leadtracker.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace leadtracker.Api.Authorization.Attributes
{
    /// <summary>
    /// Action filter attribute to validate pagination parameters (e.g. PageNumber, PageSize, Page, Limit)
    /// ensuring they are greater than 0 before executing the action method.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class ValidatePaginationAttribute : Attribute, IActionFilter
    {
        private static readonly string[] PaginationParamNames = new[]
        {
            "pagenumber", "pagesize", "page", "limit", "pageno"
        };

        public void OnActionExecuting(ActionExecutingContext context)
        {
            foreach (var arg in context.ActionArguments.Values)
            {
                if (arg == null) continue;

                var argType = arg.GetType();
                if (argType.IsPrimitive || argType == typeof(string) || argType == typeof(decimal))
                {
                    continue;
                }

                var properties = argType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                foreach (var prop in properties)
                {
                    if (PaginationParamNames.Contains(prop.Name.ToLowerInvariant()))
                    {
                        var val = prop.GetValue(arg);
                        if (val != null && Convert.ToInt64(val) <= 0)
                        {
                            context.Result = new JsonResult(new
                            {
                                message = AppMessage.InvalidPaginationParameters,
                                isError = true,
                                data = (object?)null
                            })
                            {
                                StatusCode = StatusCodes.Status400BadRequest
                            };
                            return;
                        }
                    }
                }
            }

            foreach (var kvp in context.ActionArguments)
            {
                if (PaginationParamNames.Contains(kvp.Key.ToLowerInvariant()))
                {
                    if (kvp.Value != null && Convert.ToInt64(kvp.Value) <= 0)
                    {
                        context.Result = new JsonResult(new
                        {
                            message = AppMessage.InvalidPaginationParameters,
                            isError = true,
                            data = (object?)null
                        })
                        {
                            StatusCode = StatusCodes.Status400BadRequest
                        };
                        return;
                    }
                }
            }
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }
    }
}
