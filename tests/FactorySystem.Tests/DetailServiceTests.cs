using FactorySystem.Data;
using FactorySystem.Models;
using FactorySystem.Services;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using FluentValidation.Results;
using System.Security.Claims;
using Moq;

namespace FactorySystem.Tests;

public class DetailServiceTests
{
    
    // Добавляю читалку для общей группы

    private readonly AppDbContext _fakeDb;
    private readonly Mock<IValidator<CreateDetailDto>> _fakeValidator;
    private readonly DetailService _service;

    public DetailServiceTests()
    {
        // Генерируем уникальное имя для бд
        var dbName = Guid.NewGuid().ToString();
        
        // Собираем настройки бд
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        
        // Создаем объекты и записываем их в приватные поля
        _fakeDb = new AppDbContext(options);
        
        _fakeValidator = new Mock<IValidator<CreateDetailDto>>();
        _fakeValidator.Setup(v => v.Validate(It.IsAny<CreateDetailDto>())).Returns(new ValidationResult());
        
        _service = new DetailService(_fakeDb, _fakeValidator.Object);
    }

    [Fact]
    public void Test1_CreateDetail_ReturnSuccess()
    {
        var principal = CreateFakeUser();
        
        var testUser = new User
        {
            Name = "John Doe",
            Id = 777,
            Role = "Worker",
            PasswordHash = "123"
        };
        
        _fakeDb.Users.Add(testUser);
        _fakeDb.SaveChanges();
        
        var safeDetail = new CreateDetailDto
        {
            Name = "TestDetail",
            Count = 6,
            Status = "В процессе",
        };
        
        var result = _service.CreateDetail(safeDetail, principal);
        
        Assert.True(result.IsSuccess);

        var createdDetail = _fakeDb.Details.Find(result.Value.Id);
        
        Assert.NotNull(createdDetail);
        Assert.Equal(testUser.Id, createdDetail.CreatorId);
        Assert.Equal(safeDetail.Name, createdDetail.Name);
        Assert.Equal(safeDetail.Count, createdDetail.Count);
        Assert.Equal(safeDetail.Status, createdDetail.Status);
    }

    [Fact]
    public void Test2_CreateDetail_Validator_ReturnError()
    {

        var principal = new ClaimsPrincipal();
        
        var failures = new List<ValidationFailure>
        {
            new ValidationFailure("PropName", "Some error message")
        };
        
        _fakeValidator
            .Setup(v => v.Validate(It.IsAny<CreateDetailDto>()))
            .Returns(new ValidationResult(failures));

        var invalidDto = new CreateDetailDto
        {
            Name = "TestDetail",
            Count = -34,
            Status = "В процессе"
        };

        var result = _service.CreateDetail(invalidDto, principal);
        
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validator, result.Error.Type);
        Assert.Empty(_fakeDb.Details);
    }
    
    [Fact]
    public void Test3_CreateDetail_Unauthorized_ReturnError()
    {
        var principal = CreateFakeUser();

        var safeDetail = new CreateDetailDto
        {
            Name = "TestDetail",
            Count = 6,
            Status = "В процессе"
        };
        
        var result = _service.CreateDetail(safeDetail, principal);
        
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
        Assert.Empty(_fakeDb.Details);
    }

    [Fact]
    public void Test4_GetDetailsAll_ReturnsSuccess()
    {
        var newDetail = new Detail
        {
          Name = "TestDetail",
          Id = 777,
          Count = 6,
          Status = "В процессе",
          CreatorId = 1,
        };

        var anotherDetail = new Detail
        {
            Name = "Another TestDetail",
            Id = 778,
            Count = 13,
            Status = "Готово",
            CreatorId = 2,
        };

        _fakeDb.Details.Add(newDetail);
        _fakeDb.Details.Add(anotherDetail);
        _fakeDb.SaveChanges();

        var result = _service.GetDetailsAll();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);
        Assert.Contains(
            result.Value,
            d => d.Name == newDetail.Name
                && d.Id == newDetail.Id
                && d.Count == newDetail.Count
                && d.Status == newDetail.Status
                && d.CreatorId == newDetail.CreatorId
            );
        Assert.Contains(
            result.Value, 
            d => d.Name == anotherDetail.Name
                && d.Id == anotherDetail.Id
                && d.Count == anotherDetail.Count
                && d.Status == anotherDetail.Status
                && d.CreatorId == anotherDetail.CreatorId
            );
    }

    [Fact]
    public void Test5_GetDetail_ReturnsSuccess()
    {
        var fakeDetail = new Detail()
        {
            Name = "TestDetail2",
            Id = 1,
            Count = 2,
            Status = "Готово",
            CreatorId = 2,
        };
        
        var safeDetail = new Detail()
        {
            Name = "TestDetail",
            Id = 777,
            Count = 6,
            Status = "В процессе",
            CreatorId = 1,
        };

        _fakeDb.Details.Add(fakeDetail);
        _fakeDb.Details.Add(safeDetail);
        _fakeDb.SaveChanges();

        var result = _service.GetDetail(safeDetail.Id);
        
        Assert.True(result.IsSuccess);
        Assert.Equal(safeDetail.Name, result.Value.Name);
        Assert.Equal(safeDetail.Id, result.Value.Id);
        Assert.Equal(safeDetail.Count, result.Value.Count);
        Assert.Equal(safeDetail.Status, result.Value.Status);
        Assert.Equal(safeDetail.CreatorId, result.Value.CreatorId);
    }

    [Fact]
    public void Test6_UpdateDetail_ReturnsSuccess()
    {
        var principal = CreateFakeUser();
        
        var testUser = new User
        {
            Name = "John Doe",
            Id = 1,
            Role = "Worker",
            PasswordHash = "123"
        };
        
        _fakeDb.Users.Add(testUser);
        _fakeDb.SaveChanges();

        var safeDetail = new Detail()
        {
            Name = "TestDetail",
            Id = 777,
            Count = 6,
            Status = "В процессе",
            CreatorId = 1,
        };

        _fakeDb.Details.Add(safeDetail);
        _fakeDb.SaveChanges();

        var newDetail = new CreateDetailDto()
        {
            Name = "NewDetail",
            Count = 7,
            Status = "Готово"
        };
        
        var result = _service.UpdateDetail(newDetail, principal, safeDetail.Id);
        
        var updatedDetail = _fakeDb.Details.Find(safeDetail.Id);
        
        Assert.True(result.IsSuccess);
        Assert.Equal(newDetail.Name, result.Value.Name);
        Assert.Equal(newDetail.Count, result.Value.Count);
        Assert.Equal(newDetail.Status, result.Value.Status);
        Assert.Equal(testUser.Id, result.Value.CreatorId);
        Assert.Equal(safeDetail.Id, result.Value.Id);
        
        Assert.NotNull(updatedDetail);
        Assert.Equal(newDetail.Name, updatedDetail.Name);
        Assert.Equal(newDetail.Count, updatedDetail.Count);
        Assert.Equal(newDetail.Status, updatedDetail.Status);
        Assert.Equal(testUser.Id, updatedDetail.CreatorId);
        Assert.Equal(safeDetail.Id, updatedDetail.Id);
    }

    [Fact]
    public void Test7_GetDetail_NotFound_ReturnsError()
    {
        var fakeDetail = new Detail()
        {
            Name = "TestDetail",
            Id = 777,
            Count = 6,
            Status = "В процессе",
            CreatorId = 4,
        };
        
        _fakeDb.Details.Add(fakeDetail);
        _fakeDb.SaveChanges();
        
        var result = _service.GetDetail(13);
        
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public void Test8_GetDetailsAll_EmptyDb_ReturnsEmptyList()
    {
        var result = _service.GetDetailsAll();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }

    [Fact]
    public void Test9_UpdateDetail_InvalidDto_ReturnsValidatorError()
    {
        
        var principal = new ClaimsPrincipal();
        
        var failures = new List<ValidationFailure>
        {
            new ValidationFailure("PropName", "Some error message")
        };
        
        _fakeValidator
            .Setup(v => v.Validate(It.IsAny<CreateDetailDto>()))
            .Returns(new ValidationResult(failures));

        var newDetail = new CreateDetailDto()
        {
            Name = "NewDetail",
            Count = -7,
            Status = "Готово"
        };
        
        var result = _service.UpdateDetail(newDetail, principal, 1);
        
        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(ErrorType.Validator, result.Error.Type);
    }

    [Fact]
    public void Test10_UpdateDetail_UserNotFound_ReturnsUnauthorizedError()
    {
        var principal = CreateFakeUser();

        var safeDetail = new CreateDetailDto()
        {
            Name = "TestDetail",
            Count = 6,
            Status = "В процессе"
        };
        
        var result = _service.UpdateDetail(safeDetail, principal, 1);
        
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    private ClaimsPrincipal CreateFakeUser(string name = "John Doe", string role = "Worker")
    {
        List<Claim> claims = new List<Claim>();
        claims.Add(new Claim(ClaimTypes.Name, name));
        claims.Add(new Claim(ClaimTypes.Role, role));
        claims.Add(new Claim(ClaimTypes.NameIdentifier, "1"));

        var identity = new ClaimsIdentity(claims, "Test");

        return new ClaimsPrincipal(identity);
    }
}