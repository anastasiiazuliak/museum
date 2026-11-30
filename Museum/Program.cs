using Museum.Data.Interfaces;
using Museum.Data.Managers;
using Museum.Data.Configuration;
using Museum.Data.Models;
using Museum.Data.Repositories;
using System;
using System.Text;

namespace Museum
{
    internal class Program
    {
        static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;

            try
            {
                string configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
                AppConfig config = ConfigReader.Read(configPath);
                IRepository<Exhibit, int> repository;

                switch (config.Storage.Type)
                {
                    case "Json":
                        repository = new JsonRepository<Exhibit, int>(
                            config.Storage.GetFilePath(configPath, "exhibits.json"));
                        break;
                    case "Xml":
                        repository = new XmlRepository<Exhibit, int>(
                            config.Storage.GetFilePath(configPath, "exhibits.xml"));
                        break;
                    default:
                        if (config.Storage.Type != "InMemory")
                            Console.Error.WriteLine($"Невідомий тип «{config.Storage.Type}». Використовується InMemory.");
                        repository = new InMemoryRepository<Exhibit, int>();
                        break;
                }

                Console.WriteLine($"Сховище: {repository.GetType().Name.Split('`')[0]}");
                RunDemo(repository);
                return 0;
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }

        private static void RunDemo(IRepository<Exhibit, int> repository)
        {
            ExhibitManager manager = new ExhibitManager(repository);
            int loadedCount = manager.GetAll().Count();
            Console.WriteLine($"Записів у сховищі на початку: {loadedCount}");
            if (loadedCount == 0)
            {
                AddSampleExhibits(manager);
                Console.WriteLine("Додано зразки картин, скульптур та артефактів.");
            }

            Hall hall = new Hall
            {
                Name = "Головна галерея",
                LightLux = 120,
                Humidity = 50,
                MaxWeightKg = 600,
                HasGlassCase = true
            };

            ShowMuseum(manager, hall);

            Console.WriteLine("\n=== Видалення демонстраційного запису ===");
            Artifact temporary = new(
                "Демонстраційний експонат", "Сучасність", 2000, new DateTime(2020, 1, 1),
                "Навчальна колекція", "Кераміка", "Музей");
            repository.Add(temporary);
            Console.WriteLine($"Додано запис №{temporary.Id}.");
            if (repository.Remove(temporary.Id) && repository.GetById(temporary.Id) is null)
                Console.WriteLine($"Запис №{temporary.Id} видалено.");
        }

        private static void AddSampleExhibits(ExhibitManager manager)
        {
            Painting starryNight = new Painting(
                "Зоряна ніч",
                "Вінсент ван Гог",
                "Постімпресіонізм",
                1889,
                "Олія на полотні",
                73.7,
                92.1
            )
            {
                Condition = 8
            };

            Painting girlWithPearl = new Painting(
                "Дівчина з перловою сережкою",
                "Ян Вермер",
                "Бароко",
                1665,
                "Олія на полотні",
                39,
                44.5
            )
            {
                Condition = 9
            };

            Painting arco = new Painting(
                "Вид на Арко",
                "Альбрехт Дюрер",
                "Відродження",
                1495,
                "Акварель",
                22,
                22
            )
            {
                Condition = 5,
                MaxLightLux = 50
            };

            Sculpture thinker = new Sculpture(
                "Мислитель",
                "Огюст Роден",
                "Реалізм",
                1904,
                "Бронза",
                1.8,
                500
            )
            {
                Condition = 9
            };

            Sculpture david = new Sculpture(
                "Давид",
                "Мікеланджело",
                "Відродження",
                1504,
                "Мармур",
                5.17,
                5500
            )
            {
                Condition = 8
            };

            Artifact amphora = new Artifact(
                "Амфора",
                "Античність",
                -500,
                new DateTime(2020, 5, 15),
                "Давня Греція",
                "Кераміка",
                "Афіни"
            )
            {
                Condition = 6
            };

            Artifact pectoral = new Artifact(
                "Золота пектораль",
                "Скіфська доба",
                -400,
                new DateTime(1971, 6, 21),
                "Скіфи",
                "Золото",
                "Товста Могила"
            )
            {
                Condition = 8
            };

            manager.Add(starryNight);
            manager.Add(girlWithPearl);
            manager.Add(arco);
            manager.Add(thinker);
            manager.Add(david);
            manager.Add(amphora);
            manager.Add(pectoral);
        }

        private static void ShowMuseum(ExhibitManager manager, Hall hall)
        {
            Console.WriteLine("=== Усі експонати ===");

            foreach (Exhibit exhibit in manager.GetAll())
            {
                string location = exhibit.CurrentHall ?? "поза експозицією";
                Console.WriteLine(
                    $"№{exhibit.Id} {exhibit.Name} ({exhibit.GetType().Name}), стан: {exhibit.Condition}/10, {location}"
                );
            }

            Console.WriteLine("\n=== Пошук експоната ===");

            int searchId = manager.GetAll().First().Id;
            IDisplayable? found = manager.FindById(searchId);

            if (found != null)
            {
                Console.WriteLine($"Знайдено: {found.Name}");
            }
            else
            {
                Console.WriteLine("Експонат не знайдено");
            }

            Console.WriteLine("\n=== Сортування за роком ===");

            foreach (IDisplayable exhibit in manager.SortBy(e => e.Year))
            {
                Console.WriteLine($"{exhibit.Name}: {exhibit.Year}");
            }

            Console.WriteLine("\n=== Експонати зі станом від 8 ===");

            foreach (IDisplayable exhibit in manager.FilterByMinCondition(8))
            {
                Console.WriteLine($"{exhibit.Name}: {exhibit.Condition}/10");
            }

            Console.WriteLine($"\n=== Перевірка для залу «{hall.Name}» ===");

            foreach (var item in manager.GetPlacementReport(hall))
            {
                Console.WriteLine(
                    $"{item.Exhibit.Name}: " +
                    $"{(item.Check.CanDisplay ? "можна" : "не можна")} — " +
                    $"{item.Check.Reason}"
                );
            }

            Console.WriteLine("\n=== Оновлення запису: розміщення експоната ===");
            Exhibit? candidate = manager.GetAll().FirstOrDefault(e => e.CanBeDisplayedIn(hall).CanDisplay);
            if (candidate is not null)
            {
                DisplayCheck result = manager.PlaceInHall(candidate.Id, hall);
                Console.WriteLine(result.CanDisplay
                    ? $"Запис №{candidate.Id} оновлено. «{candidate.Name}» розміщено в залі."
                    : $"Не вдалося розмістити: {result.Reason}");
            }

            Console.WriteLine("\n=== Страхова вартість у залі ===");

            decimal totalValue = manager.GetTotalInsuranceValue(hall.Name);

            Console.WriteLine($"{hall.Name}: {totalValue:N0} $");

            var exhibitss = manager.GetAll()
                .OrderBy(e=>e.Year)
                .Where(e => DateTime.Now.Year - e.Year > 300)
                .Select(e=>e.Name);

            var expencive = manager.GetAll()
                .MaxBy(e => e.CalculateInsuranceValue());

            var any = manager.GetAll()
                .Any(e => e.Condition < 7);
            Console.WriteLine(any ? "єсть" : "нема");

            var all = manager.GetAll()
                .All(e => e.IsOnDisplay);
            Console.WriteLine(all ? "єсть" : "нема");

        }

    }
}
