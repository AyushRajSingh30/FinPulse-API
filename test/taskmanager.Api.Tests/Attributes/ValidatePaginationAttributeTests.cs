using taskmanager.Api.Authorization.Attributes;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using System.Collections.Generic;
using Xunit;

namespace taskmanager.Api.Tests.Attributes
{
    public class ValidatePaginationAttributeTests
    {
        private ActionExecutingContext CreateContext(IDictionary<string, object?> actionArguments)
        {
            var httpContext = new DefaultHttpContext();
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            return new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                actionArguments,
                new object()
            );
        }

        [Fact]
        public void OnActionExecuting_PageNumberZero_SetsBadRequestResult()
        {
            // Arrange
            var filter = new CompanyFilterDto { PageNumber = 0, PageSize = 10 };
            var context = CreateContext(new Dictionary<string, object?> { { "filter", filter } });
            var attribute = new ValidatePaginationAttribute();

            // Act
            attribute.OnActionExecuting(context);

            // Assert
            var result = Assert.IsType<JsonResult>(context.Result);
            Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
        }

        [Fact]
        public void OnActionExecuting_PageSizeZero_SetsBadRequestResult()
        {
            // Arrange
            var filter = new CompanyFilterDto { PageNumber = 1, PageSize = 0 };
            var context = CreateContext(new Dictionary<string, object?> { { "filter", filter } });
            var attribute = new ValidatePaginationAttribute();

            // Act
            attribute.OnActionExecuting(context);

            // Assert
            var result = Assert.IsType<JsonResult>(context.Result);
            Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
        }

        [Fact]
        public void OnActionExecuting_ValidPageNumberAndSize_DoesNotSetResult()
        {
            // Arrange
            var filter = new CompanyFilterDto { PageNumber = 1, PageSize = 10 };
            var context = CreateContext(new Dictionary<string, object?> { { "filter", filter } });
            var attribute = new ValidatePaginationAttribute();

            // Act
            attribute.OnActionExecuting(context);

            // Assert
            Assert.Null(context.Result);
        }

        [Fact]
        public void OnActionExecuting_DirectPrimitiveZeroPage_SetsBadRequestResult()
        {
            // Arrange
            var context = CreateContext(new Dictionary<string, object?> { { "page", 0 }, { "limit", 10 } });
            var attribute = new ValidatePaginationAttribute();

            // Act
            attribute.OnActionExecuting(context);

            // Assert
            var result = Assert.IsType<JsonResult>(context.Result);
            Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
        }
    }
}
