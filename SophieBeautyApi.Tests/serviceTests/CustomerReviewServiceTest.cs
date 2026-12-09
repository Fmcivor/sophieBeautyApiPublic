using Microsoft.Extensions.Logging;
using Moq;
using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;
using sophieBeautyApi.services;

public class CustomerReviewServiceTest
{

    private readonly Mock<ICustomerReviewRepo> _customerReviewRepoMock;
    private readonly ILogger<customerReviewService> _loggerMock;

    private readonly customerReviewService _sut;

    public CustomerReviewServiceTest()
    {
        this._customerReviewRepoMock = new Mock<ICustomerReviewRepo>();
        this._loggerMock = new Mock<ILogger<customerReviewService>>().Object;

        _sut = new customerReviewService(_customerReviewRepoMock.Object, _loggerMock);
    }

    // Create test data

    private CustomerReview makeCustomerReview()
    {
        CustomerReview c = new CustomerReview("Customer Name", "This is a test review.", 5);
        c.id = "abc123";
        return c;
    }

    private CustomerReview makeEnabledCustomerReview()
    {
        CustomerReview c = new CustomerReview("Customer Name", "This is a test review.", 5);
        c.id = "abc123";
        c.isEnabled = true;
        return c;
    }





    [Fact]
    public async Task getAll_noReviews_returnsEmpty()
    {
        // Given
        _customerReviewRepoMock.Setup(r => r.GetAllAsync())
        .ReturnsAsync(new List<CustomerReview>());

        // When
        var reviews = await _sut.getAll();

        // Then
        Assert.Empty(reviews);
    }


    [Fact]
    public async Task getAll_returnsReviews()
    {
        // Given
        _customerReviewRepoMock.Setup(r => r.GetAllAsync())
        .ReturnsAsync(new List<CustomerReview> { makeCustomerReview() });

        // When

        var reviews = await _sut.getAll();

        // Then

        Assert.Single(reviews);
    }


    // create 

    [Fact]
    public async Task create_validCategory_returnsSuccess()
    {
        // Given

        _customerReviewRepoMock.Setup(r => r.CreateAsync(It.IsAny<CustomerReview>()))
        .ReturnsAsync((CustomerReview c) => c);

        // When

        var result = await _sut.create(makeCustomerReview());

        // Then

        Assert.NotNull(result);
        Assert.Equal("Customer Name", result.customerName);
        Assert.Equal("This is a test review.", result.reviewText);
        Assert.Equal(5, result.rating);
    }


    [Fact]
    public async Task getEnabledReviews_returnsEnabledReviews()
    {
        // Given
        _customerReviewRepoMock.Setup(r => r.GetEnabledAsync())
        .ReturnsAsync(new List<CustomerReview> { makeEnabledCustomerReview() });

        // When
        var enabledReviews = await _sut.getEnabled();

        // Then
        Assert.Single(enabledReviews);
        Assert.All(enabledReviews, review => Assert.True(review.isEnabled));
    }

    [Fact]
    public async Task getEnabledReviews_noEnabledReviews_returnsEmpty()
    {
        // Given
        _customerReviewRepoMock.Setup(r => r.GetEnabledAsync())
        .ReturnsAsync(new List<CustomerReview>());

        // When
        var enabledReviews = await _sut.getEnabled();

        // Then
        Assert.Empty(enabledReviews);
    }

    [Fact]
    public async Task getById_validId_returnsReview()
    {
        // Given
        var review = makeCustomerReview();
        _customerReviewRepoMock.Setup(r => r.GetByIdAsync("abc123"))
        .ReturnsAsync(review);

        // When
        var result = await _sut.getById("abc123");

        // Then
        Assert.NotNull(result);
        Assert.Equal("Customer Name", result.customerName);
        Assert.Equal("This is a test review.", result.reviewText);
        Assert.Equal(5, result.rating);
    }

    [Fact]
    public async Task getById_invalidId_returnsNull()
    {
        // Given
        _customerReviewRepoMock.Setup(r => r.GetByIdAsync("invalidId"))
        .ReturnsAsync((CustomerReview)null);

        // When
        var result = await _sut.getById("invalidId");

        // Then
        Assert.Null(result);
    }

    [Fact]
    public async Task updateStatus_validId_returnsUpdatedReview()
    {
        // Given
        var review = makeCustomerReview();
        _customerReviewRepoMock.Setup(r => r.UpdateStatusAsync("abc123", true))
        .ReturnsAsync(review);

        // When
        var result = await _sut.updateStatus("abc123", true);

        // Then
        Assert.NotNull(result);
        Assert.Equal("Customer Name", result.customerName);
        Assert.Equal("This is a test review.", result.reviewText);
        Assert.Equal(5, result.rating);
    }

    [Fact]
    public async Task updateStatus_invalidId_returnsNull()
    {
        // Given
        _customerReviewRepoMock.Setup(r => r.UpdateStatusAsync("invalidId", true))
        .ReturnsAsync((CustomerReview)null);

        // When
        var result = await _sut.updateStatus("invalidId", true);

        // Then
        Assert.Null(result);
    }

    [Fact]
    public async Task updateStatus_nullId_throwsArgumentException()
    {
        // Given
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.updateStatus(null, true));
    }

    [Fact]
    public async Task deleteById_validId_returnsTrue()
    {
        // Given
        _customerReviewRepoMock.Setup(r => r.DeleteAsync("abc123"))
        .ReturnsAsync(true);

        // When
        var result = await _sut.deleteById("abc123");

        // Then
        Assert.True(result);
    }

    [Fact]
    public async Task deleteById_invalidId_returnsFalse()
    {
        // Given
        _customerReviewRepoMock.Setup(r => r.DeleteAsync("invalidId"))
        .ReturnsAsync(false);

        // When
        var result = await _sut.deleteById("invalidId");

        // Then
        Assert.False(result);
    }

    [Fact]
    public async Task deleteById_nullId_throwsArgumentException()
    {
        // Given
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.deleteById(null));

    }
}