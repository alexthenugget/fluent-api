using System;
using System.Collections.Generic;

namespace ObjectPrinting.Tests
{
    public class Person
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Nickname;
        public double Height { get; set; }
        public int Age { get; set; }
        public Person Parent { get; set; }
        public string[] Languages { get; set; }
        public List<string> Hobbies { get; set; }
        public Dictionary<string, int> SkillLevels { get; set; }
    }
}