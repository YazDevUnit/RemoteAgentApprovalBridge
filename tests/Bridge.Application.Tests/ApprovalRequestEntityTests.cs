using Bridge.Domain.Entities;
using Bridge.Domain.Enums;
using FluentAssertions;

namespace Bridge.Application.Tests;

public class ApprovalRequestEntityTests
{
    [Fact]
    public void NewRequest_ShouldHavePendingStatus()
    {
        var request = new ApprovalRequest();
        request.Status.Should().Be(RequestStatus.Pending);
    }

    [Fact]
    public void MarkDelivered_ShouldUpdateStatus()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Pending };
        request.MarkDelivered();
        request.Status.Should().Be(RequestStatus.Delivered);
        request.DeliveredAt.Should().NotBeNull();
    }

    [Fact]
    public void MarkSeen_ShouldUpdateStatus()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Delivered };
        request.MarkSeen();
        request.Status.Should().Be(RequestStatus.Seen);
        request.SeenAt.Should().NotBeNull();
    }

    [Fact]
    public void Answer_ShouldUpdateStatusAndTimestamp()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Seen };
        request.Answer("approve", "Go ahead", null);
        request.Status.Should().Be(RequestStatus.Answered);
        request.AnsweredAt.Should().NotBeNull();
        request.AnswerText.Should().Be("Go ahead");
    }

    [Fact]
    public void Answer_WhenAlreadyAnswered_ShouldThrow()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Answered };
        var act = () => request.Answer("approve", null, null);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Answer_WhenExpired_ShouldThrow()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Expired };
        var act = () => request.Answer("approve", null, null);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Answer_WhenCancelled_ShouldThrow()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Cancelled };
        var act = () => request.Answer("approve", null, null);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Expire_ShouldUpdateStatus()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Pending };
        request.Expire();
        request.Status.Should().Be(RequestStatus.Expired);
    }

    [Fact]
    public void Expire_WhenAlreadyAnswered_ShouldNotChange()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Answered };
        request.Expire();
        request.Status.Should().Be(RequestStatus.Answered);
    }

    [Fact]
    public void Cancel_ShouldUpdateStatus()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Pending };
        request.Cancel();
        request.Status.Should().Be(RequestStatus.Cancelled);
    }

    [Fact]
    public void Cancel_WhenTerminal_ShouldNotChange()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Expired };
        request.Cancel();
        request.Status.Should().Be(RequestStatus.Expired);
    }

    [Fact]
    public void IsTerminal_ShouldReturnTrueForFinalStatuses()
    {
        new ApprovalRequest { Status = RequestStatus.Answered }.IsTerminal.Should().BeTrue();
        new ApprovalRequest { Status = RequestStatus.Expired }.IsTerminal.Should().BeTrue();
        new ApprovalRequest { Status = RequestStatus.Cancelled }.IsTerminal.Should().BeTrue();
        new ApprovalRequest { Status = RequestStatus.Failed }.IsTerminal.Should().BeTrue();
    }

    [Fact]
    public void IsTerminal_ShouldReturnFalseForActiveStatuses()
    {
        new ApprovalRequest { Status = RequestStatus.Pending }.IsTerminal.Should().BeFalse();
        new ApprovalRequest { Status = RequestStatus.Delivered }.IsTerminal.Should().BeFalse();
        new ApprovalRequest { Status = RequestStatus.Seen }.IsTerminal.Should().BeFalse();
    }

    [Fact]
    public void CanBeAnswered_ShouldReturnTrueForActiveStatuses()
    {
        new ApprovalRequest { Status = RequestStatus.Pending }.CanBeAnswered.Should().BeTrue();
        new ApprovalRequest { Status = RequestStatus.Delivered }.CanBeAnswered.Should().BeTrue();
        new ApprovalRequest { Status = RequestStatus.Seen }.CanBeAnswered.Should().BeTrue();
    }

    [Fact]
    public void Fail_ShouldSetStatusAndErrorMessage()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Pending };
        request.Fail("Something went wrong");
        request.Status.Should().Be(RequestStatus.Failed);
        request.ErrorMessage.Should().Be("Something went wrong");
    }
}
