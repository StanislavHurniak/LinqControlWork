using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Npgsql;

// 1. Класи відповідають таблицям PostgreSQL.
// numeric -> decimal; smallint -> short; NULL -> nullable (?).

// Бібліотека
class Author
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Country { get; set; } = "";
}

class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int AuthorId { get; set; }
    public short Year { get; set; }
    public decimal Price { get; set; }
    public string Genre { get; set; } = "";
}

class Loan
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public string Reader { get; set; } = "";
    public DateTime LoanDate { get; set; }
    public DateTime? ReturnDate { get; set; }
}


// Інтернет-магазин
class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string City { get; set; } = "";
}

class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
}

class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public DateTime OrderDate { get; set; }
}

class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Qty { get; set; }
}


// Університет
class Student
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string GroupName { get; set; } = "";
}

class Course
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public short Credits { get; set; }
    public string Teacher { get; set; } = "";
}

class Enrollment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public short? Grade { get; set; }
}


// Поліклініка
class Doctor
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Specialty { get; set; } = "";
}

class Patient
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public short BirthYear { get; set; }
}

class Appointment
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public int PatientId { get; set; }
    public DateTime AppointmentDate { get; set; }
    public decimal? Cost { get; set; }
}

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        Console.WriteLine("1. Бібліотека\n2. Інтернет-магазин\n3. Університет\n4. Поліклініка");
        Console.Write("Виберіть варіант: ");
        string choice = Console.ReadLine() ?? "";
        string database = choice switch
        {
            "1" => "library",
            "2" => "shop",
            "3" => "university",
            "4" => "clinic",
            _ => ""
        };
        if (database == "")
        {
            Console.WriteLine("Невідомий варіант.");
            return;
        }

        Console.Write($"Назва БД (Enter = {database}): ");
        string entered = Console.ReadLine() ?? "";
        if (!string.IsNullOrWhiteSpace(entered)) database = entered.Trim();
        Console.Write("Пароль PostgreSQL: ");
        string password = ReadPassword();

        // Builder коректно обробляє навіть пароль із крапкою з комою.
        var settings = new NpgsqlConnectionStringBuilder
        {
            Host = "localhost",
            Port = 5432,
            Database = database,
            Username = "postgres",
            Password = password
        };

        try
        {
            using var connection = new NpgsqlConnection(settings.ConnectionString);
            connection.Open();
            Console.WriteLine("Підключення успішне!");
            switch (choice)
            {
                case "1": Library(connection); break;
                case "2": Shop(connection); break;
                case "3": University(connection); break;
                case "4": Clinic(connection); break;
            }
        }
        catch (NpgsqlException ex)
        {
            Console.WriteLine("Помилка PostgreSQL: " + ex.Message);
            Environment.ExitCode = 1;
        }
    }

    // Пароль вводиться при запуску і не записується до файлу.
    static string ReadPassword()
    {
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0) password.Length--;
            }
            else if (!char.IsControl(key.KeyChar)) password.Append(key.KeyChar);
        }
        Console.WriteLine();
        return password.ToString();
    }

    // 2. Загальна функція зчитування таблиці у List<T>.
    // map описує, як один рядок reader перетворити на об'єкт.
    static List<T> Load<T>(NpgsqlConnection connection, string sql,
                           Func<NpgsqlDataReader, T> map)
    {
        var list = new List<T>();
        using var command = new NpgsqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            list.Add(map(reader));
        }
        return list;
    }

    // 3. Варіанти контрольної: завантаження всіх таблиць.

    // Бібліотека
    static void Library(NpgsqlConnection connection)
    {
        List<Author> authors = Load(connection,
            "SELECT id, name, country FROM authors ORDER BY id",
            r => new Author
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                Country = r.GetString(2)
            });
        Console.WriteLine("authors: " + authors.Count);

        List<Book> books = Load(connection,
            "SELECT id, title, author_id, year, price, genre FROM books ORDER BY id",
            r => new Book
            {
                Id = r.GetInt32(0),
                Title = r.GetString(1),
                AuthorId = r.GetInt32(2),
                Year = r.GetInt16(3),
                Price = r.GetDecimal(4),
                Genre = r.GetString(5)
            });
        Console.WriteLine("books: " + books.Count);

        List<Loan> loans = Load(connection,
            "SELECT id, book_id, reader, loan_date, return_date FROM loans ORDER BY id",
            r => new Loan
            {
                Id = r.GetInt32(0),
                BookId = r.GetInt32(1),
                Reader = r.GetString(2),
                LoanDate = r.GetFieldValue<DateOnly>(3).ToDateTime(TimeOnly.MinValue),
                ReturnDate = r.IsDBNull(4) ? null : r.GetFieldValue<DateOnly>(4).ToDateTime(TimeOnly.MinValue)
            });
        Console.WriteLine("loans: " + loans.Count);

    }

    // Інтернет-магазин
    static void Shop(NpgsqlConnection connection)
    {
        List<Customer> customers = Load(connection,
            "SELECT id, name, city FROM customers ORDER BY id",
            r => new Customer
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                City = r.GetString(2)
            });
        Console.WriteLine("customers: " + customers.Count);

        List<Product> products = Load(connection,
            "SELECT id, name, category, price FROM products ORDER BY id",
            r => new Product
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                Category = r.GetString(2),
                Price = r.GetDecimal(3)
            });
        Console.WriteLine("products: " + products.Count);

        List<Order> orders = Load(connection,
            "SELECT id, customer_id, order_date FROM orders ORDER BY id",
            r => new Order
            {
                Id = r.GetInt32(0),
                CustomerId = r.GetInt32(1),
                OrderDate = r.GetDateTime(2)
            });
        Console.WriteLine("orders: " + orders.Count);

        List<OrderItem> orderItems = Load(connection,
            "SELECT id, order_id, product_id, qty FROM order_items ORDER BY id",
            r => new OrderItem
            {
                Id = r.GetInt32(0),
                OrderId = r.GetInt32(1),
                ProductId = r.GetInt32(2),
                Qty = r.GetInt32(3)
            });
        Console.WriteLine("order_items: " + orderItems.Count);

    }

    // Університет
    static void University(NpgsqlConnection connection)
    {
        List<Student> students = Load(connection,
            "SELECT id, name, group_name FROM students ORDER BY id",
            r => new Student
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                GroupName = r.GetString(2)
            });
        Console.WriteLine("students: " + students.Count);

        List<Course> courses = Load(connection,
            "SELECT id, title, credits, teacher FROM courses ORDER BY id",
            r => new Course
            {
                Id = r.GetInt32(0),
                Title = r.GetString(1),
                Credits = r.GetInt16(2),
                Teacher = r.GetString(3)
            });
        Console.WriteLine("courses: " + courses.Count);

        List<Enrollment> enrollments = Load(connection,
            "SELECT id, student_id, course_id, grade FROM enrollments ORDER BY id",
            r => new Enrollment
            {
                Id = r.GetInt32(0),
                StudentId = r.GetInt32(1),
                CourseId = r.GetInt32(2),
                Grade = r.IsDBNull(3) ? null : r.GetInt16(3)
            });
        Console.WriteLine("enrollments: " + enrollments.Count);

    }

    // Поліклініка
    static void Clinic(NpgsqlConnection connection)
    {
        List<Doctor> doctors = Load(connection,
            "SELECT id, name, specialty FROM doctors ORDER BY id",
            r => new Doctor
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                Specialty = r.GetString(2)
            });
        Console.WriteLine("doctors: " + doctors.Count);

        List<Patient> patients = Load(connection,
            "SELECT id, name, birth_year FROM patients ORDER BY id",
            r => new Patient
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                BirthYear = r.GetInt16(2)
            });
        Console.WriteLine("patients: " + patients.Count);

        List<Appointment> appointments = Load(connection,
            "SELECT id, doctor_id, patient_id, appointment_date, cost FROM appointments ORDER BY id",
            r => new Appointment
            {
                Id = r.GetInt32(0),
                DoctorId = r.GetInt32(1),
                PatientId = r.GetInt32(2),
                AppointmentDate = r.GetDateTime(3),
                Cost = r.IsDBNull(4) ? null : r.GetDecimal(4)
            });
        Console.WriteLine("appointments: " + appointments.Count);

        Task1(doctors, appointments, "терапевт");
        Task2(patients, appointments, 1996);
        Task3(doctors, appointments);
        Task4(doctors, patients);
        Task5(patients, appointments);
        Task6(appointments);

    }

    // 4. LINQ-запити контрольної роботи.

    // Завдання 1
    static void Task1(List<Doctor> doctors,
                  List<Appointment> appointments,
                  string specialty)
    {
        var result = doctors
            .Where(d => d.Specialty == specialty)
            .GroupJoin(appointments,
                d => d.Id,
                a => a.DoctorId,
                (d, g) => new
                {
                    d.Name,
                    Count = g.Select(a => a.PatientId)
                             .Distinct().Count()
                })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Name);

        Console.WriteLine("\nЗавдання 1");

        foreach (var x in result)
        {
            Console.WriteLine($"{x.Name}: {x.Count}");
        }
    }
    // Завдання 2
    static void Task2(List<Patient> patients,
                  List<Appointment> appointments,
                  int year)
    {
        var result = patients
            .Where(p => p.BirthYear > year)
            .ToDictionary(
                p => p.Id,
                p => appointments.Count(a => a.PatientId == p.Id)
            );

        Console.WriteLine("\nЗавдання 2");

        foreach (var x in result)
        {
            Console.WriteLine($"ID: {x.Key}, Візитів: {x.Value}");
        }
    }

    // Завдання 3
    static void Task3(List<Doctor> doctors,
                  List<Appointment> appointments)
    {
        var result = doctors.GroupJoin(appointments,
            d => d.Id,
            a => a.DoctorId,
            (d, g) => new
            {
                d.Name,
                Sum = g.Sum(a => a.Cost),
                Avg = g.Average(a => a.Cost),
                Min = g.Min(a => a.Cost),
                Max = g.Max(a => a.Cost)
            });

        Console.WriteLine("\nЗавдання 3");

        foreach (var x in result)
        {
            Console.WriteLine($"{x.Name}: " +
                $"Сума: {x.Sum}, " +
                $"Середня: {x.Avg:F2}, " +
                $"Мін: {x.Min}, " +
                $"Макс: {x.Max}");
        }
    }

    // Завдання 4
    static void Task4(List<Doctor> doctors,
                  List<Patient> patients)
    {
        var result = doctors.Select(d => d.Name)
            .Concat(patients.Select(p => p.Name))
            .Select(name => new
            {
                Name = name,
                Parts = name.Split(new[] { ' ', '.' },
                    StringSplitOptions.RemoveEmptyEntries)
            })
            .OrderBy(x => x.Parts.ElementAtOrDefault(0))
            .ThenBy(x => x.Parts.ElementAtOrDefault(1))
            .ThenBy(x => x.Parts.ElementAtOrDefault(2));

        Console.WriteLine("\nЗавдання 4");

        foreach (var x in result)
        {
            Console.WriteLine(x.Name);
        }
    }

    // Завдання 5
    static void Task5(List<Patient> patients,
                  List<Appointment> appointments)
    {
        var result = patients.GroupJoin(appointments,
            p => p.Id,
            a => a.PatientId,
            (p, g) => new
            {
                p.Id,
                p.Name,
                First = g.Min(a => (DateTime?)a.AppointmentDate),
                Last = g.Max(a => (DateTime?)a.AppointmentDate)
            });

        Console.WriteLine("\nЗавдання 5");

        foreach (var x in result)
        {
            Console.WriteLine($"{x.Id}. {x.Name}: " +
                $"Перший: {x.First?.ToString("dd.MM.yyyy") ?? "Немає"}, " +
                $"Останній: {x.Last?.ToString("dd.MM.yyyy") ?? "Немає"}");
        }
    }

    // Завдання 6
    static void Task6(List<Appointment> appointments)
    {
        var result = appointments
            .GroupBy(a => new
            {
                a.AppointmentDate.Year,
                a.AppointmentDate.Month
            })
            .Select(g => new
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                Count = g.Count(),
                Total = g.Sum(a => a.Cost)
            })
            .OrderByDescending(x => x.Total);

        Console.WriteLine("\nЗавдання 6");

        foreach (var x in result)
        {
            Console.WriteLine($"{x.Month:D2}.{x.Year}: " +
                $"Прийомів: {x.Count}, Сума: {x.Total} грн");
        }
    }

    // Завдання 7

    // Завдання 8
}
