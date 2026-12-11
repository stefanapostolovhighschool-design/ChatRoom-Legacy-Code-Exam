using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

using ChatRoom.WebApp.Models.ChatRoom;
using ChatRoom.WebApp.Models.Message;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    /// <summary>Boundary values for the validation rules that the controllers rely on.</summary>
    [TestFixture]
    public class ModelValidationTests
    {
        private static bool IsValid(object model)
            => Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true);

        [TestCase(null, false)]
        [TestCase("", false)]
        [TestCase("abc", false)]   // MinRoomName - 1
        [TestCase("abcd", true)]   // MinRoomName
        public void ChatRoomName_LowerBoundary(string name, bool expected)
            => Assert.That(IsValid(new ChatRoomFormModel { Name = name }), Is.EqualTo(expected));

        [TestCase(30, true)]   // MaxRoomName
        [TestCase(31, false)]  // MaxRoomName + 1
        public void ChatRoomName_UpperBoundary(int length, bool expected)
            => Assert.That(IsValid(new ChatRoomFormModel { Name = new string('a', length) }), Is.EqualTo(expected));

        [TestCase(null, false)]
        [TestCase("", false)]
        [TestCase("a", true)]
        public void Message_LowerBoundary(string content, bool expected)
            => Assert.That(IsValid(new MessageFormModel { NewMessage = content }), Is.EqualTo(expected));

        [TestCase(1000, true)]   // MaxMessageContent
        [TestCase(1001, false)]  // MaxMessageContent + 1
        public void Message_UpperBoundary(int length, bool expected)
            => Assert.That(IsValid(new MessageFormModel { NewMessage = new string('a', length) }), Is.EqualTo(expected));
    }
}
