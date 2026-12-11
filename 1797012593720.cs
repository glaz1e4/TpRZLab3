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

namespace ShoppingCart.Tests.Controllers
{
    public class CategoryControllerTests
    {
        private static readonly List<Category> MockCategories = new()
        {
            new Category { Id = 1, Name = "Electronics", DisplayOrder = 1 },
            new Category { Id = 2, Name = "Books", DisplayOrder = 2 },
            new Category { Id = 3, Name = "Clothing", DisplayOrder = 3 }
        };

        [Fact]
        public void GetCategories_All_ReturnAllCategories()
        {
            // Arrange
            var repositoryMock = new Mock<ICategoryRepository>();
            repositoryMock.Setup(r => r.GetAll(It.IsAny<string>()))
                .Returns(MockCategories);

            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.Category).Returns(repositoryMock.Object);

            var controller = new CategoryController(mockUnitOfWork.Object);

            // Act
            var result = controller.Get();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(MockCategories.Count, result.Categories.Count());
            Assert.Equal(MockCategories, result.Categories);
        }

        [Fact]
        public void GetCategory_ValidId_ReturnsCategory()
        {
            // Arrange
            var expectedCategory = MockCategories.First();
            var repositoryMock = new Mock<ICategoryRepository>();
            repositoryMock.Setup(r => r.GetT(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<string>()))
                .Returns(expectedCategory);

            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.Category).Returns(repositoryMock.Object);

            var controller = new CategoryController(mockUnitOfWork.Object);

            // Act
            var result = controller.Get(expectedCategory.Id);

            // Assert
            Assert.NotNull(result.Category);
            Assert.Equal(expectedCategory.Id, result.Category.Id);
            Assert.Equal(expectedCategory.Name, result.Category.Name);
        }

        [Fact]
        public void GetCategory_InvalidId_ReturnsNullCategory()
        {
            // Arrange
            var repositoryMock = new Mock<ICategoryRepository>();
            repositoryMock.Setup(r => r.GetT(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<string>()))
                .Returns((Category)null);

            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.Category).Returns(repositoryMock.Object);

            var controller = new CategoryController(mockUnitOfWork.Object);

            // Act
            var result = controller.Get(999);

            // Assert
            Assert.Null(result.Category);
        }

        [Fact]
        public void CreateUpdate_NewCategory_AddsCategoryAndSaves()
        {
            // Arrange
            var repositoryMock = new Mock<ICategoryRepository>();
            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.Category).Returns(repositoryMock.Object);

            var controller = new CategoryController(mockUnitOfWork.Object);
            var newCategory = new Category { Id = 0, Name = "Gadgets", DisplayOrder = 4 };
            var vm = new CategoryVM { Category = newCategory };

            // Act
            controller.CreateUpdate(vm);

            // Assert
            repositoryMock.Verify(r => r.Add(newCategory), Times.Once);
            mockUnitOfWork.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void CreateUpdate_ExistingCategory_UpdatesCategoryAndSaves()
        {
            // Arrange
            var repositoryMock = new Mock<ICategoryRepository>();
            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.Category).Returns(repositoryMock.Object);

            var controller = new CategoryController(mockUnitOfWork.Object);
            var existingCategory = new Category { Id = 2, Name = "Updated Books", DisplayOrder = 2 };
            var vm = new CategoryVM { Category = existingCategory };

            // Act
            controller.CreateUpdate(vm);

            // Assert
            repositoryMock.Verify(r => r.Update(existingCategory), Times.Once);
            mockUnitOfWork.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void DeleteData_ExistingCategory_DeletesAndSaves()
        {
            // Arrange
            var categoryToDelete = MockCategories.First();
            var repositoryMock = new Mock<ICategoryRepository>();
            repositoryMock.Setup(r => r.GetT(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<string>()))
                .Returns(categoryToDelete);

            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.Category).Returns(repositoryMock.Object);

            var controller = new CategoryController(mockUnitOfWork.Object);

            // Act
            controller.DeleteData(categoryToDelete.Id);

            // Assert
            repositoryMock.Verify(r => r.Delete(categoryToDelete), Times.Once);
            mockUnitOfWork.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void DeleteData_NonExistingCategory_ThrowsException()
        {
            // Arrange
            var repositoryMock = new Mock<ICategoryRepository>();
            repositoryMock.Setup(r => r.GetT(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<string>()))
                .Returns((Category)null);

            var mockUnitOfWork = new Mock<IUnitOfWork>();
            mockUnitOfWork.Setup(uow => uow.Category).Returns(repositoryMock.Object);

            var controller = new CategoryController(mockUnitOfWork.Object);

            // Act & Assert
            Assert.Throws<Exception>(() => controller.DeleteData(999));
        }
    }
}