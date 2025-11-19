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
            printer
                //1. Исключить из сериализации свойства определенного типа
                .ExcludingType<Guid>()
                //2. Указать альтернативный способ сериализации для определенного типа
                .Printing<int>().Using(val => $"{val} years old")
                //3. Для числовых типов указать культуру
                .Printing<double>(CultureInfo.GetCultureInfo("ru-RU"))
                //4. Настроить сериализацию конкретного свойства
                .Printing(p => p.Name).Using(name => $"Name: {name}")
                //5. Настроить обрезание строковых свойств (метод должен быть виден только для строковых свойств)
                .Printing(p => p.Name).Trim(3)
                //6. Исключить из сериализации конкретного свойства
                .ExcludingProperty(p => p.Age);


            var s = printer.PrintToString(person);
            Console.WriteLine(s);
            //7. Синтаксический сахар в виде метода расширения, сериализующего по-умолчанию 
            var s1 = person.PrintToString();
            Console.WriteLine(s1);
            //8. ...с конфигурированием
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
            printer.ExcludingType<int>();

            var result = printer.PrintToString(person);

            result.Should().NotContain("Age =");
        }
        [Test]
        public void Excludes_SpecificProperty()
        {
            printer.ExcludingProperty(p => p.Name);

            var result = printer.PrintToString(person);

            result.Should().NotContain("Name =");
        }
        [Test]
        public void Excludes_SpecificField()
        {
            printer.ExcludingProperty(p => p.Nickname);

            var result = printer.PrintToString(person);

            result.Should().NotContain("Nickname =");
        }
        [Test]
        public void UsesCustomSerialization_ForType()
        {
            printer.Printing<int>().Using(i => $"Int {i}");

            var result = printer.PrintToString(person);

            result.Should().Contain("Age = Int 19");
        }
        [Test]
        public void UsesCustomSerialization_ForSpecificProperty()
        {
            printer.Printing(p => p.Age).Using(age => $"{age} years old");

            var result = printer.PrintToString(person);

            result.Should().Contain("Age = 19 years old");
        }
        [Test]
        public void UsesCustomSerialization_ForSpecificField()
        {
            printer.Printing(p => p.Nickname).Using(n => $"User: {n}");

            var result = printer.PrintToString(person);

            result.Should().Contain("Nickname = User: AlexProj");
        }
        [Test]
        public void UsesCulture_ForType()
        {
            printer.Printing<double>(CultureInfo.GetCultureInfo("en-US"));

            var result = printer.PrintToString(person);

            result.Should().Contain("Height = 173.5");
        }
        [Test]
        public void TrimesString_WhenConfigured()
        {
            printer.Printing(p => p.Name).Trim(2);

            var result = printer.PrintToString(person);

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