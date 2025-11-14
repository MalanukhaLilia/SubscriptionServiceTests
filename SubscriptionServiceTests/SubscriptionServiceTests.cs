using Moq;
using Subscription_Service.Models;
using Subscription_Service.Services;
using Subscription_Service.Services.Interfaces;

namespace SubscriptionServiceTests
{
    public class SubscriptionServiceTests
    {
        private readonly Mock<IMemberRepository> _repo = new();
        private readonly Mock<IPaymentService> _payment = new();
        private readonly Mock<INotificationService> _notify = new();
        private readonly SubscriptionService _service;

        public SubscriptionServiceTests()
        {
            _service = new SubscriptionService(_repo.Object, _payment.Object, _notify.Object);
        }

        /// <summary>
        /// Tests that RenewSubscription returns true when payment is verified.
        /// </summary>
        [Fact]
        public void RenewSubscription_ReturnsTrue_WhenPaymentSucceeds()
        {
            var member = new Member { Id = 5, IsActive = false };
            _repo.Setup(r => r.GetById(5)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(5, 15.99m)).Returns(true);

            var result = _service.RenewSubscription(5, 15.99m, 31);

            Assert.True(result);
        }

        /// <summary>
        /// Tests that RenewSubscription returns false when payment verification fails.
        /// </summary>
        [Fact]
        public void RenewSubscription_ReturnsFalse_WhenPaymentFails()
        {
            var member = new Member { Id = 6, IsActive = true };
            _repo.Setup(r => r.GetById(6)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(6, 10.0m)).Returns(false);

            var result = _service.RenewSubscription(6, 10.0m, 30);

            Assert.False(result);
        }

        /// <summary>
        /// Checks that RenewSubscription throws ArgumentException if the member ID is not found.
        /// </summary>
        [Fact]
        public void RenewSubscription_ThrowsArgumentException_WhenMemberNotFound()
        {
            _repo.Setup(r => r.GetById(It.IsAny<int>())).Returns((Member)null);

            Assert.Throws<ArgumentException>(() => _service.RenewSubscription(904, 15.99m, 31));
        }

        /// <summary>
        /// Verifies that Update and SendNotification are called exactly once on success.
        /// </summary>
        [Fact]
        public void RenewSubscription_CallsUpdateAndNotify_WhenSuccessful()
        {
            var memberToUpdate = new Member { Id = 7 };
            _repo.Setup(r => r.GetById(7)).Returns(memberToUpdate);
            _payment.Setup(p => p.VerifyPayment(7, 25.0m)).Returns(true);

            _service.RenewSubscription(7, 25.0m, 30);

            _repo.Verify(r => r.Update(memberToUpdate), Times.Once());
            _notify.Verify(n => n.SendNotification("Subscription renewed!", 7), Times.Once());
        }

        /// <summary>
        /// Verifies that Update and SendNotification are NOT called when payment fails.
        /// </summary>
        [Fact]
        public void RenewSubscription_DoesNotCallUpdateOrNotify_WhenPaymentFails()
        {
            var member = new Member { Id = 8 };
            _repo.Setup(r => r.GetById(8)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(8, 10.0m)).Returns(false);

            _service.RenewSubscription(8, 10.0m, 30);

            _repo.Verify(r => r.Update(It.IsAny<Member>()), Times.Never());
            _notify.Verify(n => n.SendNotification(It.IsAny<string>(), It.IsAny<int>()), Times.Never());
        }

        /// <summary>
        /// Checks that member properties (IsActive, SubscriptionEnd) are correctly updated.
        /// </summary>
        [Fact]
        public void RenewSubscription_UpdatesMemberPropertiesCorrectly()
        {
            var member = new Member { Id = 9, IsActive = false, SubscriptionEnd = null };
            _repo.Setup(r => r.GetById(9)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(9, 15.99m)).Returns(true);

            _service.RenewSubscription(9, 15.99m, 31);

            _repo.Verify(r => r.Update(It.Is<Member>(m =>
                m.Id == 9 &&
                m.IsActive == true &&
                m.SubscriptionEnd > DateTime.Now.AddDays(30)
            )), Times.Once());
        }


        /// <summary>
        /// Checks that DeactivateExpiredMembers correctly finds and deactivates an expired member.
        /// </summary>
        [Fact]
        public void DeactivateExpiredMembers_DeactivatesOneMember()
        {
            var expiredUser = new Member { Id = 10, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(-2) };
            var activeUser = new Member { Id = 11, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(2) };
            var memberList = new List<Member> { expiredUser, activeUser };
            _repo.Setup(r => r.GetAll()).Returns(memberList);

            _service.DeactivateExpiredMembers();

            Assert.False(expiredUser.IsActive);
            Assert.True(activeUser.IsActive);

            _repo.Verify(r => r.Update(expiredUser), Times.Once());
            _repo.Verify(r => r.Update(activeUser), Times.Never());
            _notify.Verify(n => n.SendNotification("Membership expired", 10), Times.Once());
        }

        /// <summary>
        /// Checks that DeactivateExpiredMembers does not update anything if the list is empty.
        /// </summary>
        [Fact]
        public void DeactivateExpiredMembers_HandlesEmptyList()
        {
            var emptyList = new List<Member>();
            _repo.Setup(r => r.GetAll()).Returns(emptyList);

            _service.DeactivateExpiredMembers();

            Assert.Empty(emptyList);
            _repo.Verify(r => r.Update(It.IsAny<Member>()), Times.Never());
            _notify.Verify(n => n.SendNotification(It.IsAny<string>(), It.IsAny<int>()), Times.Never());
        }

        /// <summary>
        /// Parameterized test for various renewal scenarios.
        /// </summary>
        [Theory]
        [InlineData(12, true, true)]
        [InlineData(13, false, false)]
        public void RenewSubscription_HandlesDifferentScenarios(int memberId, bool paymentSuccess, bool expectedResult)
        {
            var member = new Member { Id = memberId };
            _repo.Setup(r => r.GetById(memberId)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(memberId, 15.99m)).Returns(paymentSuccess);

            var result = _service.RenewSubscription(memberId, 15.99m, 31);

            Assert.Equal(expectedResult, result);
        }

        /// <summary>
        /// Checks that the subscription end date is actually updated and not the same as before.
        /// </summary>
        [Fact]
        public void RenewSubscription_UpdatesSubscriptionEndDate()
        {
            var oldDate = DateTime.Now.AddDays(-5);
            var member = new Member { Id = 77, IsActive = true, SubscriptionEnd = oldDate };
            _repo.Setup(r => r.GetById(77)).Returns(member);
            _payment.Setup(p => p.VerifyPayment(77, 15.99m)).Returns(true);

            _service.RenewSubscription(77, 15.99m, 31);

            Assert.NotNull(member.SubscriptionEnd);
            Assert.NotEqual(oldDate, member.SubscriptionEnd);
        }

        /// <summary>
        /// Checks that the service deactivates all, not just one, expired members.
        /// </summary>
        [Fact]
        public void DeactivateExpiredMembers_DeactivatesAllExpiredMembers()
        {
            var expiredUser1 = new Member { Id = 30, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(-7) };
            var activeUser = new Member { Id = 31, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(7) };
            var expiredUser2 = new Member { Id = 32, IsActive = true, SubscriptionEnd = DateTime.Now.AddDays(-2) };

            var memberList = new List<Member> { expiredUser1, activeUser, expiredUser2 };
            _repo.Setup(r => r.GetAll()).Returns(memberList);

            _service.DeactivateExpiredMembers();

            Assert.False(expiredUser1.IsActive);
            Assert.False(expiredUser2.IsActive);
            Assert.True(activeUser.IsActive);

            _repo.Verify(r => r.Update(It.IsAny<Member>()), Times.Exactly(2));
            _notify.Verify(n => n.SendNotification("Membership expired", It.IsAny<int>()), Times.Exactly(2));
        }
    }

}
