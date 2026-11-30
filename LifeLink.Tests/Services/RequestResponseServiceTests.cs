
using System;
using System.Threading;
using System.Threading.Tasks;

using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Application.Services;
using LifeLink.Domain.Entities;
using LifeLink.Domain.Enums;

using Moq;
using Xunit;

namespace LifeLink.Tests.Services;

public class RequestResponseServiceTests
{
    private readonly Mock<IRequestResponseRepository> _responseRepositoryMock;
    private readonly Mock<IBloodRequestRepository> _bloodRequestRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<INotificationService> _notificationMock;

    private readonly RequestResponseService _service;

    public RequestResponseServiceTests()
    {
        _responseRepositoryMock = new Mock<IRequestResponseRepository>();
        _bloodRequestRepositoryMock = new Mock<IBloodRequestRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _notificationMock = new Mock<INotificationService>();

        // Execute the transaction operation directly during unit testing.
        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>(
                async (operation, cancellationToken) =>
                    await operation(cancellationToken));

        _service = new RequestResponseService(
            _responseRepositoryMock.Object,
            _bloodRequestRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _notificationMock.Object);
    }

    #region Test Data Helpers

    private static BloodRequest CreateOpenRequest()
    {
        var now = DateTime.UtcNow;

        return new BloodRequest
        {
            Id = 101,
            RequesterId = 20,
            CityId = 1,
            BloodGroup = "O+",
            HospitalName = "KMC Hospital",
            HospitalAddress = "Mangaluru",
            UnitsRequired = 2,
            Urgency = RequestUrgency.Critical,
            Status = BloodRequestStatus.Open,
            CreatedAt = now,
            ExpiresAt = now.AddDays(2)
        };
    }

    private void SetupBloodRequest(
        BloodRequest? request,
        int requestId = 101)
    {
        _bloodRequestRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(
                requestId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
    }

    private void SetupEligibleDonor(
        int userId = 10,
        int donorProfileId = 5,
        string bloodGroup = "O+")
    {
        _responseRepositoryMock
            .Setup(r => r.GetEligibleDonorProfileIdAsync(
                userId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(donorProfileId);

        _responseRepositoryMock
            .Setup(r => r.GetEligibleDonorBloodGroupAsync(
                userId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(bloodGroup);
    }

    #endregion

    #region SubmitResponseAsync Tests

    [Fact]
    public async Task SubmitResponseAsync_ValidRequest_CreatesPendingResponse()
    {
        // Arrange
        SetupBloodRequest(CreateOpenRequest());
        SetupEligibleDonor();

        _responseRepositoryMock
            .Setup(r => r.ExistsAsync(
                101,
                5,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _responseRepositoryMock
            .Setup(r => r.AddAsync(
                It.IsAny<RequestResponse>(),
                It.IsAny<CancellationToken>()))
            .Callback<RequestResponse, CancellationToken>(
                (response, _) => response.Id = 201)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.SubmitResponseAsync(101, 10);

        // Assert
        Assert.Equal(201, result);

        _responseRepositoryMock.Verify(
            r => r.AddAsync(
                It.Is<RequestResponse>(response =>
                    response.BloodRequestId == 101 &&
                    response.DonorId == 5 &&
                    response.Status == RequestResponseStatus.Pending),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _notificationMock.Verify(
            n => n.NotifyUserAsync(
                20,
                "NewBloodRequestResponse",
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWorkMock.Verify(
            u => u.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(101, 0)]
    [InlineData(101, -1)]
    public async Task SubmitResponseAsync_InvalidIds_ThrowsArgumentException(
        int bloodRequestId,
        int userId)
    {
        // Act
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.SubmitResponseAsync(
                bloodRequestId,
                userId));

        // Assert
        _bloodRequestRepositoryMock.Verify(
            r => r.GetByIdForUpdateAsync(
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _responseRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<RequestResponse>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _notificationMock.Verify(
            n => n.NotifyUserAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SubmitResponseAsync_RequestDoesNotExist_ThrowsKeyNotFoundException()
    {
        // Arrange
        SetupBloodRequest(null, 999);

        // Act
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _service.SubmitResponseAsync(999, 10));

        // Assert
        _responseRepositoryMock.Verify(
            r => r.GetEligibleDonorProfileIdAsync(
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _responseRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<RequestResponse>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(BloodRequestStatus.Fulfilled)]
    [InlineData(BloodRequestStatus.Cancelled)]
    public async Task SubmitResponseAsync_RequestNotAcceptingResponses_ThrowsInvalidOperationException(
        BloodRequestStatus status)
    {
        // Arrange
        var request = CreateOpenRequest();
        request.Status = status;

        SetupBloodRequest(request);

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SubmitResponseAsync(101, 10));

        // Assert
        _responseRepositoryMock.Verify(
            r => r.GetEligibleDonorProfileIdAsync(
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _responseRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<RequestResponse>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SubmitResponseAsync_PartiallyFulfilledRequest_AllowsResponse()
    {
        // Arrange
        var request = CreateOpenRequest();
        request.Status = BloodRequestStatus.PartiallyFulfilled;

        SetupBloodRequest(request);
        SetupEligibleDonor();

        _responseRepositoryMock
            .Setup(r => r.ExistsAsync(
                101,
                5,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _responseRepositoryMock
            .Setup(r => r.AddAsync(
                It.IsAny<RequestResponse>(),
                It.IsAny<CancellationToken>()))
            .Callback<RequestResponse, CancellationToken>(
                (response, _) => response.Id = 202)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.SubmitResponseAsync(101, 10);

        // Assert
        Assert.Equal(202, result);

        _responseRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<RequestResponse>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SubmitResponseAsync_DonorProfileNotEligible_ThrowsInvalidOperationException()
    {
        // Arrange
        SetupBloodRequest(CreateOpenRequest());

        _responseRepositoryMock
            .Setup(r => r.GetEligibleDonorProfileIdAsync(
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SubmitResponseAsync(101, 10));

        // Assert
        _responseRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<RequestResponse>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _notificationMock.Verify(
            n => n.NotifyUserAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SubmitResponseAsync_DonorBloodGroupIncompatible_ThrowsInvalidOperationException()
    {
        // Arrange
        SetupBloodRequest(CreateOpenRequest());

        // B+ cannot donate red blood cells to an O+ recipient.
        SetupEligibleDonor(bloodGroup: "B+");

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SubmitResponseAsync(101, 10));

        // Assert
        Assert.Contains(
            "not compatible",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);

        _responseRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<RequestResponse>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SubmitResponseAsync_DonorAlreadyResponded_ThrowsInvalidOperationException()
    {
        // Arrange
        SetupBloodRequest(CreateOpenRequest());
        SetupEligibleDonor();

        _responseRepositoryMock
            .Setup(r => r.ExistsAsync(
                101,
                5,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SubmitResponseAsync(101, 10));

        // Assert
        _responseRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<RequestResponse>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _notificationMock.Verify(
            n => n.NotifyUserAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateResponseStatusAsync_AcceptDonorBloodGroupNotFound_ThrowsInvalidOperationException()
    {
        var response = RequestResponse.Reconstitute(
            201, 101, 5, RequestResponseStatus.Pending, DateTime.UtcNow);

        SetupBloodRequest(CreateOpenRequest());

        _responseRepositoryMock
            .Setup(r => r.GetByIdAsync(201, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _responseRepositoryMock
            .Setup(r => r.GetDonorBloodGroupByProfileIdAsync(
                5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateResponseStatusAsync(
                201, 20, RequestResponseStatus.Accepted));

        _responseRepositoryMock.Verify(r => r.LockDonorForCommitmentAsync(
            It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateResponseStatusAsync_AcceptDonorBloodGroupIncompatible_ThrowsInvalidOperationException()
    {
        var response = RequestResponse.Reconstitute(
            201, 101, 5, RequestResponseStatus.Pending, DateTime.UtcNow);

        SetupBloodRequest(CreateOpenRequest());

        _responseRepositoryMock
            .Setup(r => r.GetByIdAsync(201, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _responseRepositoryMock
            .Setup(r => r.GetDonorBloodGroupByProfileIdAsync(
                5, It.IsAny<CancellationToken>()))
            .ReturnsAsync("B+");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateResponseStatusAsync(
                201, 20, RequestResponseStatus.Accepted));

        _responseRepositoryMock.Verify(r => r.LockDonorForCommitmentAsync(
            It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateResponseStatusAsync_AcceptDonorHasOtherActiveCommitment_ThrowsInvalidOperationException()
    {
        var response = RequestResponse.Reconstitute(
            201, 101, 5, RequestResponseStatus.Pending, DateTime.UtcNow);

        SetupBloodRequest(CreateOpenRequest());

        _responseRepositoryMock
            .Setup(r => r.GetByIdAsync(201, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _responseRepositoryMock
            .Setup(r => r.GetDonorBloodGroupByProfileIdAsync(
                5, It.IsAny<CancellationToken>()))
            .ReturnsAsync("O+");

        _responseRepositoryMock
            .Setup(r => r.HasOtherActiveCommitmentAsync(
                5, 201, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateResponseStatusAsync(
                201, 20, RequestResponseStatus.Accepted));

        _responseRepositoryMock.Verify(r => r.LockDonorForCommitmentAsync(
            5, It.IsAny<CancellationToken>()), Times.Once);

        _responseRepositoryMock.Verify(r => r.UpdateAsync(
            It.IsAny<RequestResponse>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateResponseStatusAsync_RejectResponse_LeavesRequestOpen()
    {
        var response = RequestResponse.Reconstitute(
            201, 101, 5, RequestResponseStatus.Pending, DateTime.UtcNow);

        var request = CreateOpenRequest();

        SetupBloodRequest(request);

        _responseRepositoryMock
            .SetupSequence(r => r.GetByIdAsync(201, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response)
            .ReturnsAsync(response);

        _responseRepositoryMock
            .Setup(r => r.GetAcceptedResponseCountAsync(
                101, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        await _service.UpdateResponseStatusAsync(
            201, 20, RequestResponseStatus.Rejected);

        Assert.Equal(RequestResponseStatus.Rejected, response.Status);
        Assert.Equal(BloodRequestStatus.Open, request.Status);

        _responseRepositoryMock.Verify(r => r.LockDonorForCommitmentAsync(
            It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateResponseStatusAsync_AcceptEnoughDonors_DoesNotFulfillRequestUntilDonationConfirmation()
    {
        // Arrange
        var response = RequestResponse.Reconstitute(
            201,
            101,
            5,
            RequestResponseStatus.Pending,
            DateTime.UtcNow);

        var request = CreateOpenRequest();

        SetupBloodRequest(request);

        _responseRepositoryMock
            .SetupSequence(r => r.GetByIdAsync(
                201,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response)
            .ReturnsAsync(response);

        _responseRepositoryMock
            .Setup(r => r.GetDonorBloodGroupByProfileIdAsync(
                5,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("O+");

        _responseRepositoryMock
            .Setup(r => r.HasOtherActiveCommitmentAsync(
                5,
                201,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _responseRepositoryMock
            .Setup(r => r.GetAcceptedResponseCountAsync(
                101,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        // Act
        await _service.UpdateResponseStatusAsync(
            201,
            20,
            RequestResponseStatus.Accepted);

        // Assert
        Assert.Equal(
            RequestResponseStatus.Accepted,
            response.Status);

        // Accepted responses do not mean donations are completed.
        Assert.Equal(
            BloodRequestStatus.Open,
            request.Status);

        _responseRepositoryMock.Verify(
            r => r.UpdateAsync(
                response,
                It.IsAny<CancellationToken>()),
            Times.Once);

        // Request status must not be updated by this service.
        _bloodRequestRepositoryMock.Verify(
            r => r.UpdateAsync(
                It.IsAny<BloodRequest>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion
}
