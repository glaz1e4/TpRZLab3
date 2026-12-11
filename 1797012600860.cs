using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using Xunit;
using Moq;
using ShoppingCart.DataAccess;
using ShoppingCart.Models;
using ShoppingCart.Web.Controllers;
using ShoppingCart.Web.ViewModels;
using ShoppingCart.Utility;

namespace ShoppingCart.Tests.Controllers
{
    public class OrderControllerTests
    {
        [Fact]
        public void OrderDetails_ValidOrderId_ReturnsOrderVM()
        {
            // Arrange
            var orderHeader = new OrderHeader { Id = 10, Name = "Ihor Pavlov", OrderStatus = "Pending" };
            var orderDetails = new List<OrderDetail>
            {
                new OrderDetail { Id = 1, OrderHeaderId = 10, ProductId = 5, Count = 2, Price = 150.0 }
            };

            var orderHeaderRepoMock = new Mock<IOrderHeaderRepository>();
            orderHeaderRepoMock.Setup(r => r.GetT(It.IsAny<Expression<Func<OrderHeader, bool>>>(), It.IsAny<string>()))
                .Returns(orderHeader);

            var orderDetailRepoMock = new Mock<IOrderDetailRepository>();
            orderDetailRepoMock.Setup(r => r.GetAll(It.IsAny<Expression<Func<OrderDetail, bool>>>(), It.IsAny<string>()))
                .Returns(orderDetails);

            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.OrderHeader).Returns(orderHeaderRepoMock.Object);
            mockUnitOfWork.Setup(uow => uow.OrderDetail).Returns(orderDetailRepoMock.Object);

            var controller = new OrderController(mockUnitOfWork.Object);

            // Act
            var result = controller.OrderDetails(10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(10, result.OrderHeader.Id);
            Assert.Single(result.OrderDetail);
            Assert.Equal(150.0, result.OrderDetail.First().Price);
        }

        [Fact]
        public void SetToInProcess_ValidOrder_UpdatesStatus()
        {
            // Arrange
            var orderHeaderRepoMock = new Mock<IOrderHeaderRepository>();
            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.OrderHeader).Returns(orderHeaderRepoMock.Object);

            var controller = new OrderController(mockUnitOfWork.Object);
            var vm = new OrderVM { OrderHeader = new OrderHeader { Id = 10 } };

            // Act
            controller.SetToInProcess(vm);

            // Assert
            orderHeaderRepoMock.Verify(r => r.UpdateStatus(10, OrderStatus.StatusInProcess, null), Times.Once);
            mockUnitOfWork.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void SetToShipped_ValidTracking_UpdatesOrder()
        {
            // Arrange
            var existingHeader = new OrderHeader { Id = 15, OrderStatus = OrderStatus.StatusInProcess };
            var orderHeaderRepoMock = new Mock<IOrderHeaderRepository>();
            orderHeaderRepoMock.Setup(r => r.GetT(It.IsAny<Expression<Func<OrderHeader, bool>>>(), It.IsAny<string>()))
                .Returns(existingHeader);

            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.OrderHeader).Returns(orderHeaderRepoMock.Object);

            var controller = new OrderController(mockUnitOfWork.Object);
            var vm = new OrderVM
            {
                OrderHeader = new OrderHeader { Id = 15, Carrier = "Nova Poshta", TrackingNumber = "20450012345678" }
            };

            // Act
            controller.SetToShipped(vm);

            // Assert
            Assert.Equal("Nova Poshta", existingHeader.Carrier);
            Assert.Equal("20450012345678", existingHeader.TrackingNumber);
            Assert.Equal(OrderStatus.StatusShipped, existingHeader.OrderStatus);
            orderHeaderRepoMock.Verify(r => r.Update(existingHeader), Times.Once);
            mockUnitOfWork.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void SetToCancelOrder_UnpaidOrder_CancelsWithoutRefund()
        {
            // Arrange
            var unpaidOrder = new OrderHeader { Id = 20, PaymentStatus = PaymentStatus.StatusPending };
            var orderHeaderRepoMock = new Mock<IOrderHeaderRepository>();
            orderHeaderRepoMock.Setup(r => r.GetT(It.IsAny<Expression<Func<OrderHeader, bool>>>(), It.IsAny<string>()))
                .Returns(unpaidOrder);

            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.OrderHeader).Returns(orderHeaderRepoMock.Object);

            var controller = new OrderController(mockUnitOfWork.Object);
            var vm = new OrderVM { OrderHeader = new OrderHeader { Id = 20 } };

            // Act
            controller.SetToCancelOrder(vm);

            // Assert
            orderHeaderRepoMock.Verify(r => r.UpdateStatus(20, OrderStatus.StatusCancelled, null), Times.Once);
            mockUnitOfWork.Verify(uow => uow.Save(), Times.Once);
        }

        [Theory]
        [InlineData("pending")]
        [InlineData("approved")]
        [InlineData("inprocess")]
        [InlineData("shipped")]
        public void GetAllOrders_ByStatus_ReturnsFilteredOrders(string status)
        {
            // Arrange
            var orders = new List<OrderHeader>
            {
                new OrderHeader { Id = 1, OrderStatus = OrderStatus.StatusPending },
                new OrderHeader { Id = 2, OrderStatus = OrderStatus.StatusApproved },
                new OrderHeader { Id = 3, OrderStatus = OrderStatus.StatusInProcess },
                new OrderHeader { Id = 4, OrderStatus = OrderStatus.StatusShipped }
            };

            var orderHeaderRepoMock = new Mock<IOrderHeaderRepository>();
            orderHeaderRepoMock.Setup(r => r.GetAll(It.IsAny<Expression<Func<OrderHeader, bool>>>(), It.IsAny<string>()))
                .Returns(orders);

            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.OrderHeader).Returns(orderHeaderRepoMock.Object);

            var controller = new OrderController(mockUnitOfWork.Object);

            // Act
            var result = controller.GetAllOrders(status);

            // Assert
            Assert.NotNull(result);
        }
    }
}