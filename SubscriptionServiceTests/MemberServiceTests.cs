using Moq;
using Subscription_Service.Models;
using Subscription_Service.Services;
using Subscription_Service.Services.Interfaces;

namespace SubscriptionServiceTests
{
    public class MemberServiceTests
    {
        private readonly Mock<IMemberRepository> _repo = new();
        private readonly MemberService _service;

        public MemberServiceTests()
        {
            _service = new MemberService(_repo.Object);
        }

        /// <summary>
        /// Tests that GetMember returns a valid user when one is found.
        /// </summary>
        [Fact]
        public void GetMember_ReturnsValidMember_WhenExists()
        {
            var testUser = new Member { Id = 88, Name = "Maria" };
            _repo.Setup(r => r.GetById(88)).Returns(testUser);

            var result = _service.GetMember(88);

            Assert.NotNull(result);
            Assert.Equal(88, result.Id);
            Assert.Equal("Maria", result.Name);
        }

        /// <summary>
        /// Tests if GetMember returns null for a non-existing member ID.
        /// </summary>
        [Fact]
        public void GetMember_ReturnsNull_WhenNotExists()
        {
            _repo.Setup(r => r.GetById(It.IsAny<int>())).Returns((Member)null);

            var result = _service.GetMember(101);

            Assert.Null(result);
        }

        /// <summary>
        /// Verifies that IsActive returns true for a member who is active.
        /// </summary>
        [Fact]
        public void IsActive_ReturnsTrue_WhenMemberIsActive()
        {
            var activeMember = new Member { Id = 22, IsActive = true };
            _repo.Setup(r => r.GetById(22)).Returns(activeMember);

            var result = _service.IsActive(22);

            Assert.True(result);
        }

        /// <summary>
        /// Verifies that IsActive returns false for a member who is not active.
        /// </summary>
        [Fact]
        public void IsActive_ReturnsFalse_WhenMemberIsInactive()
        {
            var testMember = new Member { Id = 33, IsActive = false };
            _repo.Setup(r => r.GetById(33)).Returns(testMember);

            var result = _service.IsActive(33);

            Assert.False(result);
        }

        /// <summary>
        /// Verifies that IsActive returns false when the member is not found.
        /// </summary>
        [Fact]
        public void IsActive_ReturnsFalse_WhenMemberNotFound()
        {
            _repo.Setup(r => r.GetById(It.IsAny<int>())).Returns((Member)null);

            var result = _service.IsActive(101);

            Assert.False(result);
        }
    }
}
