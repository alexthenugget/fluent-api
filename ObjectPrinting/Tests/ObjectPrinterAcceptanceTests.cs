using System;
using System.Collections.Generic;
using System.Globalization;
using FluentAssertions;
using NUnit.Framework;

namespace ObjectPrinting.Tests
{
    [TestFixture]
    public class ObjectPrinterAcceptanceTests
    {
        private Person person;
        private PrintingConfig<Person> printer;
             
        [SetUp]
        public void SetUp()
        {
            person = new Person
            {
                Name = "Alex",
                Age = 19,
                Height = 173.5,
                Nickname = "AlexProj",
                Languages = new [] {"English", "Russian", "Chinese"},
                Hobbies = new List<string> {"Coding", "Sleeping", "Gaming"},
                SkillLevels = new Dictionary<string, int> {{"C#", 90}, {"Git", 80}, {"SQL", 70}}
            };
            
            printer = ObjectPrinter.For<Person>();
        }

        [Test]
        public void Demo()
        {
            var demoPrinter = printer
                .ExcludingType<Guid>()
                .Printing<int>().Using(val => $"{val} years old")
                .Printing<double>(CultureInfo.GetCultureInfo("ru-RU"))
                .Printing(p => p.Name).Using(name => $"Name: {name}")
                .Printing(p => p.Name).Trim(3)
                .ExcludingProperty(p => p.Age);

            var s = demoPrinter.PrintToString(person);
            Console.WriteLine(s);

            var s1 = person.PrintToString();
            Console.WriteLine(s1);
            
            var s2 = person.PrintToString(c => c
                .ExcludingType<int>()
                .Printing(p => p.Name).Trim(1));
            Console.WriteLine(s2);
        }

        [Test]
        public void NoConfig_PropertiesAndFieldsValidation()
        {
            var result = printer.PrintToString(person);

            result.Should().Contain("Name = Alex")
                .And.Contain("Nickname = AlexProj");
        }
        [Test]
        public void Excludes_SpecificType()
        {
            var config = printer.ExcludingType<int>();

            var result = config.PrintToString(person);

            result.Should().NotContain("Age =");
        }
        [Test]
        public void Excludes_SpecificProperty()
        {
            var config = printer.ExcludingProperty(p => p.Name);

            var result = config.PrintToString(person);

            result.Should().NotContain("Name =");
        }
        [Test]
        public void Excludes_SpecificField()
        {
            var config = printer.ExcludingProperty(p => p.Nickname);

            var result = config.PrintToString(person);

            result.Should().NotContain("Nickname =");
        }
        [Test]
        public void UsesCustomSerialization_ForType()
        {
            var config = printer.Printing<int>().Using(i => $"Int {i}");

            var result = config.PrintToString(person);

            result.Should().Contain("Age = Int 19");
        }
        [Test]
        public void UsesCustomSerialization_ForSpecificProperty()
        {
            var config = printer.Printing(p => p.Age).Using(age => $"{age} years old");

            var result = config.PrintToString(person);

            result.Should().Contain("Age = 19 years old");
        }
        [Test]
        public void UsesCustomSerialization_ForSpecificField()
        {
            var config = printer.Printing(p => p.Nickname).Using(n => $"User: {n}");

            var result = config.PrintToString(person);

            result.Should().Contain("Nickname = User: AlexProj");
        }
        [Test]
        public void UsesCulture_ForType()
        {
            var config = printer.Printing<double>(CultureInfo.GetCultureInfo("en-US"));

            var result = config.PrintToString(person);

            result.Should().Contain("Height = 173.5");
        }
        [Test]
        public void TrimesString_WhenConfigured()
        {
            var config = printer.Printing(p => p.Name).Trim(2);

            var result = config.PrintToString(person);

            result.Should().Contain("Name = Al")
                .And.NotContain("Name = Alex");
        }
        
        [Test]
        public void PrintsArray()
        {
            var result = printer.PrintToString(person);

            result.Should().Contain("Languages = String[]")
                .And.Contain("English")
                .And.Contain("Russian")
                .And.Contain("Chinese");
        }
        [Test]
        public void PrintsList()
        {
            var result = printer.PrintToString(person);

            result.Should().Contain("Hobbies = List`1")
                .And.Contain("Coding")
                .And.Contain("Sleeping")
                .And.Contain("Gaming");
        }
        [Test]
        public void PrintsDictionary()
        {
            var result = printer.PrintToString(person);

            result.Should().Contain("SkillLevels = Dictionary`2")
                .And.Contain("Key = C#")
                .And.Contain("Value = 90")
                .And.Contain("Key = Git")
                .And.Contain("Value = 80")
                .And.Contain("Key = SQL")
                .And.Contain("Value = 70");
        }
        [Test]
        public void HandlesCircularReferences()
        {
            var person1 = new Person { Name = "Person1" };
            var person2 = new Person { Name = "Person2" };
            person1.Parent = person2;
            person2.Parent = person1;

            var result = printer.PrintToString(person1);
            result.Should().Contain("Parent = Cyclic reference");
        }
    }
}