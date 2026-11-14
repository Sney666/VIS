using System;
using System.Collections.Generic;
using System.Linq;

namespace RezervaceMistnosti
{
    public interface IRelocationStrategy
    {
        Mistnost FindAlternativeRoom(Mistnost originalRoom, int requiredCapacity, IEnumerable<Mistnost> availableRooms);
    }

    public class SameBuildingStrategy : IRelocationStrategy
    {
        public Mistnost FindAlternativeRoom(Mistnost originalRoom, int requiredCapacity, IEnumerable<Mistnost> availableRooms)
        {
            return availableRooms
                .Where(m => m.Id != originalRoom.Id
                         && m.Budova == originalRoom.Budova
                         && m.StavMistnosti == "VOLNA"
                         && m.Kapacita >= requiredCapacity)
                .OrderBy(m => m.Kapacita)
                .FirstOrDefault();
        }
    }

    public class VipRelocationStrategy : IRelocationStrategy
    {
        public Mistnost FindAlternativeRoom(Mistnost originalRoom, int requiredCapacity, IEnumerable<Mistnost> availableRooms)
        {
            return availableRooms
                .Where(m => m.Id != originalRoom.Id
                         && m.StavMistnosti == "VOLNA"
                         && m.Kapacita >= requiredCapacity)
                .OrderByDescending(m => m.Kapacita)
                .ThenByDescending(m => m.Rozmery?.SpocitejPlochu() ?? 0)
                .FirstOrDefault();
        }
    }

    public class RelocationPlanner
    {
        private IRelocationStrategy _strategy;

        public RelocationPlanner(IRelocationStrategy strategy)
        {
            _strategy = strategy;
        }

        public void SetStrategy(IRelocationStrategy strategy)
        {
            _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        }

        public Mistnost FindReplacement(Mistnost originalRoom, int requiredCapacity, IEnumerable<Mistnost> allRooms)
        {
            return _strategy.FindAlternativeRoom(originalRoom, requiredCapacity, allRooms);
        }
    }
}