using System.Text;
using System.Text.Json;

namespace Ivy.NativeJsonDiff.Benchmarks.TestData;

public static class JsonPayloadGenerator
{
    public static readonly string[] AllCategories =
        ["Small", "Medium", "Large", "DeepNested", "ArrayHeavy", "ApiResponse", "ConfigFile", "LargeStateTree", "VeryLargeStateTree", "WidgetTree"];

    public static (byte[] Old, byte[] New) Generate(string category) => category switch
    {
        "Small" => GenerateSmall(),
        "Medium" => GenerateMedium(),
        "Large" => GenerateLarge(),
        "DeepNested" => GenerateDeepNested(),
        "ArrayHeavy" => GenerateArrayHeavy(),
        "ApiResponse" => GenerateApiResponse(),
        "ConfigFile" => GenerateConfigFile(),
        "LargeStateTree" => GenerateLargeStateTree(),
        "VeryLargeStateTree" => GenerateVeryLargeStateTree(),
        "WidgetTree" => GenerateWidgetTree(),
        _ => throw new ArgumentException($"Unknown category: {category}")
    };

    private static (byte[] Old, byte[] New) GenerateSmall()
    {
        var old = new Dictionary<string, object>();
        var @new = new Dictionary<string, object>();
        for (int i = 0; i < 10; i++)
        {
            old[$"field{i}"] = $"value{i}";
            @new[$"field{i}"] = i == 5 ? "changed" : $"value{i}";
        }

        return (Serialize(old), Serialize(@new));
    }

    private static (byte[] Old, byte[] New) GenerateMedium()
    {
        var old = new Dictionary<string, object>();
        var @new = new Dictionary<string, object>();
        for (int i = 0; i < 100; i++)
        {
            old[$"field{i}"] = $"value{i}";
            @new[$"field{i}"] = i % 10 == 0 ? "changed" : $"value{i}";
        }

        return (Serialize(old), Serialize(@new));
    }

    private static (byte[] Old, byte[] New) GenerateLarge()
    {
        var old = new Dictionary<string, object>();
        var @new = new Dictionary<string, object>();
        for (int i = 0; i < 1000; i++)
        {
            old[$"field{i}"] = $"value{i}_padding_{new string('x', 30)}";
            @new[$"field{i}"] = i % 10 == 0
                ? $"changed_{i}"
                : $"value{i}_padding_{new string('x', 30)}";
        }

        return (Serialize(old), Serialize(@new));
    }

    private static (byte[] Old, byte[] New) GenerateDeepNested()
    {
        static Dictionary<string, object> BuildNested(int depth, int value)
        {
            if (depth == 0)
                return new Dictionary<string, object> { ["leaf"] = value };

            return new Dictionary<string, object>
            {
                [$"level{depth}"] = BuildNested(depth - 1, value),
                [$"sibling{depth}"] = $"data{depth}"
            };
        }

        var old = BuildNested(10, 1);
        var @new = BuildNested(10, 2);

        return (Serialize(old), Serialize(@new));
    }

    private static (byte[] Old, byte[] New) GenerateArrayHeavy()
    {
        var oldItems = new List<object>();
        var newItems = new List<object>();
        for (int i = 0; i < 150; i++)
        {
            var item = new Dictionary<string, object>
            {
                ["id"] = i,
                ["name"] = $"item{i}",
                ["value"] = i * 10
            };
            oldItems.Add(item);

            if (i % 15 != 0) // Remove every 15th item
            {
                var newItem = new Dictionary<string, object>
                {
                    ["id"] = i,
                    ["name"] = i % 7 == 0 ? $"modified{i}" : $"item{i}",
                    ["value"] = i * 10
                };
                newItems.Add(newItem);
            }
        }

        // Add some new items
        for (int i = 150; i < 160; i++)
        {
            newItems.Add(new Dictionary<string, object>
            {
                ["id"] = i,
                ["name"] = $"new_item{i}",
                ["value"] = i * 10
            });
        }

        var old = new Dictionary<string, object> { ["items"] = oldItems };
        var @new = new Dictionary<string, object> { ["items"] = newItems };

        return (Serialize(old), Serialize(@new));
    }

    private static (byte[] Old, byte[] New) GenerateApiResponse()
    {
        var oldObj = new Dictionary<string, object>
        {
            ["id"] = 42,
            ["username"] = "alice",
            ["email"] = "alice@example.com",
            ["profile"] = new Dictionary<string, object>
            {
                ["firstName"] = "Alice",
                ["lastName"] = "Smith",
                ["bio"] = "Software engineer passionate about distributed systems.",
                ["avatarUrl"] = "https://example.com/avatars/alice.png",
                ["address"] = new Dictionary<string, object>
                {
                    ["street"] = "123 Main St",
                    ["city"] = "San Francisco",
                    ["state"] = "CA",
                    ["zip"] = "94102",
                    ["country"] = "US"
                }
            },
            ["orders"] = Enumerable.Range(1, 20).Select(i => new Dictionary<string, object>
            {
                ["orderId"] = $"ORD-{i:D4}",
                ["date"] = $"2025-{(i % 12) + 1:D2}-{(i % 28) + 1:D2}",
                ["status"] = i % 4 == 0 ? "shipped" : i % 3 == 0 ? "processing" : "delivered",
                ["total"] = 19.99 + i * 5.50,
                ["items"] = Enumerable.Range(1, 3).Select(j => new Dictionary<string, object>
                {
                    ["sku"] = $"SKU-{i * 100 + j}",
                    ["name"] = $"Product {j}",
                    ["quantity"] = j,
                    ["price"] = 9.99 + j * 2.50
                }).ToList<object>()
            }).ToList<object>(),
            ["metadata"] = new Dictionary<string, object>
            {
                ["createdAt"] = "2024-01-15T08:30:00Z",
                ["updatedAt"] = "2025-06-20T14:22:00Z",
                ["lastLogin"] = "2025-06-20T14:22:00Z",
                ["preferences"] = new Dictionary<string, object>
                {
                    ["theme"] = "dark",
                    ["language"] = "en",
                    ["notifications"] = true
                }
            }
        };

        var newObj = new Dictionary<string, object>
        {
            ["id"] = 42,
            ["username"] = "alice",
            ["email"] = "alice_smith@example.com",
            ["profile"] = new Dictionary<string, object>
            {
                ["firstName"] = "Alice",
                ["lastName"] = "Smith",
                ["bio"] = "Staff engineer focused on high-performance systems and Rust.",
                ["avatarUrl"] = "https://example.com/avatars/alice_v2.png",
                ["address"] = new Dictionary<string, object>
                {
                    ["street"] = "456 Oak Ave",
                    ["city"] = "Portland",
                    ["state"] = "OR",
                    ["zip"] = "97201",
                    ["country"] = "US"
                }
            },
            ["orders"] = Enumerable.Range(1, 22).Select(i => new Dictionary<string, object>
            {
                ["orderId"] = $"ORD-{i:D4}",
                ["date"] = $"2025-{(i % 12) + 1:D2}-{(i % 28) + 1:D2}",
                ["status"] = i > 20 ? "pending" : i % 4 == 0 ? "shipped" : i % 3 == 0 ? "processing" : "delivered",
                ["total"] = 19.99 + i * 5.50,
                ["items"] = Enumerable.Range(1, 3).Select(j => new Dictionary<string, object>
                {
                    ["sku"] = $"SKU-{i * 100 + j}",
                    ["name"] = $"Product {j}",
                    ["quantity"] = j,
                    ["price"] = 9.99 + j * 2.50
                }).ToList<object>()
            }).ToList<object>(),
            ["metadata"] = new Dictionary<string, object>
            {
                ["createdAt"] = "2024-01-15T08:30:00Z",
                ["updatedAt"] = "2025-07-01T09:15:00Z",
                ["lastLogin"] = "2025-07-01T09:15:00Z",
                ["preferences"] = new Dictionary<string, object>
                {
                    ["theme"] = "light",
                    ["language"] = "en",
                    ["notifications"] = false
                }
            }
        };

        return (Serialize(oldObj), Serialize(newObj));
    }

    private static (byte[] Old, byte[] New) GenerateConfigFile()
    {
        var oldConfig = new Dictionary<string, object>
        {
            ["connectionStrings"] = new Dictionary<string, object>
            {
                ["defaultConnection"] = "Server=localhost;Database=myapp;User Id=sa;Password=secret;",
                ["readReplica"] = "Server=replica.internal;Database=myapp;User Id=reader;Password=readonly;",
                ["cache"] = "redis://localhost:6379/0"
            },
            ["logging"] = new Dictionary<string, object>
            {
                ["logLevel"] = new Dictionary<string, object>
                {
                    ["default"] = "Information",
                    ["Microsoft"] = "Warning",
                    ["Microsoft.Hosting.Lifetime"] = "Information",
                    ["System.Net.Http"] = "Warning"
                },
                ["console"] = new Dictionary<string, object>
                {
                    ["includeScopes"] = true,
                    ["timestampFormat"] = "yyyy-MM-dd HH:mm:ss"
                }
            },
            ["featureFlags"] = new Dictionary<string, object>
            {
                ["enableNewDashboard"] = false,
                ["enableBetaApi"] = true,
                ["maxUploadSizeMb"] = 50,
                ["maintenanceMode"] = false,
                ["rateLimiting"] = new Dictionary<string, object>
                {
                    ["enabled"] = true,
                    ["requestsPerMinute"] = 100,
                    ["burstSize"] = 20
                }
            },
            ["authentication"] = new Dictionary<string, object>
            {
                ["jwt"] = new Dictionary<string, object>
                {
                    ["issuer"] = "https://auth.example.com",
                    ["audience"] = "myapp-api",
                    ["expirationMinutes"] = 60,
                    ["refreshExpirationDays"] = 30
                },
                ["oauth"] = new Dictionary<string, object>
                {
                    ["google"] = new Dictionary<string, object>
                    {
                        ["clientId"] = "google-client-id",
                        ["enabled"] = true
                    },
                    ["github"] = new Dictionary<string, object>
                    {
                        ["clientId"] = "github-client-id",
                        ["enabled"] = false
                    }
                }
            }
        };

        var newConfig = new Dictionary<string, object>
        {
            ["connectionStrings"] = new Dictionary<string, object>
            {
                ["defaultConnection"] = "Server=db.prod.internal;Database=myapp;User Id=sa;Password=new_secret;Encrypt=true;",
                ["readReplica"] = "Server=replica.internal;Database=myapp;User Id=reader;Password=readonly;",
                ["cache"] = "redis://cache.prod.internal:6379/0",
                ["analytics"] = "Server=analytics.internal;Database=events;User Id=writer;Password=analytics_pw;"
            },
            ["logging"] = new Dictionary<string, object>
            {
                ["logLevel"] = new Dictionary<string, object>
                {
                    ["default"] = "Warning",
                    ["Microsoft"] = "Error",
                    ["Microsoft.Hosting.Lifetime"] = "Information",
                    ["System.Net.Http"] = "Error"
                },
                ["console"] = new Dictionary<string, object>
                {
                    ["includeScopes"] = false,
                    ["timestampFormat"] = "yyyy-MM-dd HH:mm:ss"
                }
            },
            ["featureFlags"] = new Dictionary<string, object>
            {
                ["enableNewDashboard"] = true,
                ["enableBetaApi"] = true,
                ["maxUploadSizeMb"] = 100,
                ["maintenanceMode"] = false,
                ["rateLimiting"] = new Dictionary<string, object>
                {
                    ["enabled"] = true,
                    ["requestsPerMinute"] = 200,
                    ["burstSize"] = 50
                }
            },
            ["authentication"] = new Dictionary<string, object>
            {
                ["jwt"] = new Dictionary<string, object>
                {
                    ["issuer"] = "https://auth.example.com",
                    ["audience"] = "myapp-api",
                    ["expirationMinutes"] = 30,
                    ["refreshExpirationDays"] = 14
                },
                ["oauth"] = new Dictionary<string, object>
                {
                    ["google"] = new Dictionary<string, object>
                    {
                        ["clientId"] = "google-client-id",
                        ["enabled"] = true
                    },
                    ["github"] = new Dictionary<string, object>
                    {
                        ["clientId"] = "github-client-id-v2",
                        ["enabled"] = true
                    }
                }
            }
        };

        return (Serialize(oldConfig), Serialize(newConfig));
    }

    private static (byte[] Old, byte[] New) GenerateLargeStateTree()
    {
        var rng = new Random(42);

        static Dictionary<string, object> BuildUser(int id, string name, string email)
        {
            return new Dictionary<string, object>
            {
                ["id"] = id,
                ["name"] = name,
                ["email"] = email,
                ["active"] = id % 5 != 0
            };
        }

        static Dictionary<string, object> BuildProduct(int id, double price, int stock)
        {
            string cat = (id % 5) switch { 0 => "electronics", 1 => "books", 2 => "clothing", 3 => "food", _ => "other" };
            return new Dictionary<string, object>
            {
                ["id"] = id,
                ["name"] = $"Product {id}",
                ["description"] = $"Description for product {id} with details about features and usage.",
                ["price"] = price,
                ["stock"] = stock,
                ["category"] = cat,
                ["tags"] = new List<object> { $"tag{id % 10}", $"tag{id % 7}", $"tag{id % 3}" }
            };
        }

        var oldUsers = new Dictionary<string, object>();
        var newUsers = new Dictionary<string, object>();
        for (int i = 1; i <= 100; i++)
        {
            oldUsers[$"{i}"] = BuildUser(i, $"User {i}", $"user{i}@example.com");
            if (i % 10 == 0)
                newUsers[$"{i}"] = BuildUser(i, $"User {i} (Updated)", $"user{i}_new@example.com");
            else
                newUsers[$"{i}"] = BuildUser(i, $"User {i}", $"user{i}@example.com");
        }
        // Add new users
        for (int i = 101; i <= 105; i++)
            newUsers[$"{i}"] = BuildUser(i, $"User {i}", $"user{i}@example.com");

        var oldProducts = new Dictionary<string, object>();
        var newProducts = new Dictionary<string, object>();
        for (int i = 1; i <= 200; i++)
        {
            var price = 9.99 + rng.NextDouble() * 90;
            var stock = rng.Next(0, 500);
            oldProducts[$"{i}"] = BuildProduct(i, price, stock);
            if (i % 20 == 0)
                newProducts[$"{i}"] = BuildProduct(i, price * 1.1, stock - 10);
            else
                newProducts[$"{i}"] = BuildProduct(i, price, stock);
        }

        var oldCarts = new Dictionary<string, object>();
        var newCarts = new Dictionary<string, object>();
        for (int i = 1; i <= 50; i++)
        {
            var items = Enumerable.Range(1, 5).Select(j => new Dictionary<string, object>
            {
                ["productId"] = (i * 5 + j) % 200 + 1,
                ["quantity"] = j
            }).ToList<object>();

            oldCarts[$"{i}"] = new Dictionary<string, object>
            {
                ["userId"] = i,
                ["items"] = items,
                ["total"] = 49.99 + i * 3.50
            };

            if (i % 5 == 0)
            {
                var newItems = Enumerable.Range(1, 6).Select(j => new Dictionary<string, object>
                {
                    ["productId"] = (i * 5 + j) % 200 + 1,
                    ["quantity"] = j + 1
                }).ToList<object>();

                newCarts[$"{i}"] = new Dictionary<string, object>
                {
                    ["userId"] = i,
                    ["items"] = newItems,
                    ["total"] = 79.99 + i * 3.50
                };
            }
            else
            {
                newCarts[$"{i}"] = new Dictionary<string, object>
                {
                    ["userId"] = i,
                    ["items"] = items,
                    ["total"] = 49.99 + i * 3.50
                };
            }
        }

        var oldState = new Dictionary<string, object>
        {
            ["entities"] = new Dictionary<string, object>
            {
                ["users"] = oldUsers,
                ["products"] = oldProducts,
                ["carts"] = oldCarts
            },
            ["ui"] = new Dictionary<string, object>
            {
                ["selectedUserId"] = 1,
                ["currentPage"] = "dashboard",
                ["sidebarOpen"] = true,
                ["filters"] = new Dictionary<string, object>
                {
                    ["category"] = "all",
                    ["priceRange"] = new List<object> { 0, 100 },
                    ["inStockOnly"] = false
                }
            },
            ["session"] = new Dictionary<string, object>
            {
                ["token"] = "abc123",
                ["expiresAt"] = "2025-12-31T23:59:59Z"
            }
        };

        var newState = new Dictionary<string, object>
        {
            ["entities"] = new Dictionary<string, object>
            {
                ["users"] = newUsers,
                ["products"] = newProducts,
                ["carts"] = newCarts
            },
            ["ui"] = new Dictionary<string, object>
            {
                ["selectedUserId"] = 42,
                ["currentPage"] = "products",
                ["sidebarOpen"] = false,
                ["filters"] = new Dictionary<string, object>
                {
                    ["category"] = "electronics",
                    ["priceRange"] = new List<object> { 10, 200 },
                    ["inStockOnly"] = true
                }
            },
            ["session"] = new Dictionary<string, object>
            {
                ["token"] = "xyz789",
                ["expiresAt"] = "2026-06-30T23:59:59Z"
            }
        };

        return (Serialize(oldState), Serialize(newState));
    }

    private static (byte[] Old, byte[] New) GenerateVeryLargeStateTree()
    {
        // Target: ~2MB per document with deeply hierarchical structure
        // 50 departments x 20 employees x nested profile (address, 22 skills, metadata)
        // Arithmetic expressions match Rust generate_very_large_state_tree() in diff_bench.rs
        // for cross-language benchmark comparison parity (no RNG needed).

        static Dictionary<string, object> BuildEmployee(int deptId, int empId, bool mutate)
        {
            var salary = 75000 + ((deptId * 37 + empId * 13) % 50000);
            var skills = new List<object>();
            for (int s = 0; s < 22; s++)
            {
                skills.Add(new Dictionary<string, object>
                {
                    ["name"] = mutate && s == 0 ? $"updated_skill_{deptId}_{empId}" : $"skill_{s}",
                    ["level"] = (s * 3 + empId) % 10 + 1,
                    ["yearsExperience"] = (s * 7 + deptId) % 20 + 1
                });
            }

            return new Dictionary<string, object>
            {
                ["id"] = deptId * 1000 + empId,
                ["name"] = mutate ? $"Employee {empId} (Promoted)" : $"Employee {empId}",
                ["email"] = mutate ? $"emp{empId}.new@dept{deptId}.example.com" : $"emp{empId}@dept{deptId}.example.com",
                ["active"] = true,
                ["salary"] = mutate ? salary + 5000 : salary,
                ["profile"] = new Dictionary<string, object>
                {
                    ["address"] = new Dictionary<string, object>
                    {
                        ["street"] = $"{100 + empId} Main St",
                        ["city"] = $"City_{deptId}",
                        ["state"] = $"ST",
                        ["zip"] = $"{10000 + deptId * 100 + empId}",
                        ["country"] = "US"
                    },
                    ["skills"] = skills,
                    ["metadata"] = new Dictionary<string, object>
                    {
                        ["hireDate"] = $"20{15 + (empId % 10):D2}-{(empId % 12) + 1:D2}-{(empId % 28) + 1:D2}",
                        ["lastReview"] = mutate ? "2026-03-15" : "2025-12-01",
                        ["performanceScore"] = mutate ? 3.0 + ((deptId * 17 + empId * 23) % 200) / 100.0 : ((deptId * 17 + empId * 23) % 500) / 100.0,
                        ["notes"] = $"Employee notes for emp {empId} in department {deptId}. This contains detailed performance information and career progression data."
                    }
                }
            };
        }

        var oldDepartments = new List<object>();
        var newDepartments = new List<object>();

        for (int d = 0; d < 50; d++)
        {
            var oldEmployees = new List<object>();
            var newEmployees = new List<object>();

            for (int e = 0; e < 20; e++)
            {
                // Mutate ~5% of employees: 1 per department (every 20th in each dept)
                bool shouldMutate = e == d % 20;
                oldEmployees.Add(BuildEmployee(d, e, false));
                newEmployees.Add(BuildEmployee(d, e, shouldMutate));
            }

            oldDepartments.Add(new Dictionary<string, object>
            {
                ["id"] = d,
                ["name"] = $"Department {d}",
                ["budget"] = 1000000 + d * 50000,
                ["location"] = $"Building {d / 10 + 1}, Floor {d % 10 + 1}",
                ["employees"] = oldEmployees
            });

            newDepartments.Add(new Dictionary<string, object>
            {
                ["id"] = d,
                ["name"] = d % 25 == 0 ? $"Department {d} (Restructured)" : $"Department {d}",
                ["budget"] = d % 25 == 0 ? 1500000 + d * 50000 : 1000000 + d * 50000,
                ["location"] = $"Building {d / 10 + 1}, Floor {d % 10 + 1}",
                ["employees"] = newEmployees
            });
        }

        var oldState = new Dictionary<string, object>
        {
            ["organization"] = new Dictionary<string, object>
            {
                ["name"] = "Acme Corp",
                ["departments"] = oldDepartments,
                ["totalEmployees"] = 1000,
                ["fiscalYear"] = 2025
            },
            ["metadata"] = new Dictionary<string, object>
            {
                ["version"] = 1,
                ["generatedAt"] = "2025-06-01T00:00:00Z",
                ["schema"] = "v2.1"
            }
        };

        var newState = new Dictionary<string, object>
        {
            ["organization"] = new Dictionary<string, object>
            {
                ["name"] = "Acme Corp",
                ["departments"] = newDepartments,
                ["totalEmployees"] = 1000,
                ["fiscalYear"] = 2026
            },
            ["metadata"] = new Dictionary<string, object>
            {
                ["version"] = 2,
                ["generatedAt"] = "2026-01-15T00:00:00Z",
                ["schema"] = "v2.1"
            }
        };

        return (Serialize(oldState), Serialize(newState));
    }

    private static (byte[] Old, byte[] New) GenerateWidgetTree()
    {
        // Mirrors the Ivy-Framework benchmark structure: a widget component tree
        // with deeply nested objects, arrays of children, and props sub-objects.
        // 200 form elements, each with 10 child inputs containing props objects.
        // Target: ~100KB-200KB payload (between ApiResponse and LargeStateTree).

        static Dictionary<string, object> BuildInput(int formId, int inputId, bool mutate)
        {
            return new Dictionary<string, object>
            {
                ["id"] = $"input-{formId}-{inputId}",
                ["type"] = "TextInput",
                ["props"] = new Dictionary<string, object>
                {
                    ["value"] = mutate ? $"updated-value-{formId}-{inputId}" : $"value-{formId}-{inputId}",
                    ["placeholder"] = $"Enter field {inputId}",
                    ["disabled"] = false,
                    ["validation"] = new Dictionary<string, object>
                    {
                        ["required"] = inputId < 3,
                        ["maxLength"] = 100 + inputId * 10,
                        ["pattern"] = inputId % 2 == 0 ? "^[a-zA-Z]+$" : ".*"
                    }
                }
            };
        }

        static Dictionary<string, object> BuildForm(int formId, bool mutate)
        {
            var inputs = new List<object>();
            for (int i = 0; i < 10; i++)
            {
                inputs.Add(BuildInput(formId, i, mutate));
            }

            return new Dictionary<string, object>
            {
                ["id"] = $"form-{formId}",
                ["type"] = "Form",
                ["props"] = new Dictionary<string, object>
                {
                    ["title"] = mutate ? $"Form {formId} (Updated)" : $"Form {formId}",
                    ["visible"] = true,
                    ["order"] = formId
                },
                ["children"] = inputs
            };
        }

        var oldForms = new List<object>();
        var newForms = new List<object>();

        for (int i = 0; i < 200; i++)
        {
            oldForms.Add(BuildForm(i, false));
            // Mutate every 5th form's inputs
            newForms.Add(BuildForm(i, i % 5 == 0));
        }

        var oldTree = new Dictionary<string, object>
        {
            ["id"] = "root",
            ["type"] = "Application",
            ["version"] = 1,
            ["children"] = oldForms
        };

        var newTree = new Dictionary<string, object>
        {
            ["id"] = "root",
            ["type"] = "Application",
            ["version"] = 2,
            ["children"] = newForms
        };

        return (Serialize(oldTree), Serialize(newTree));
    }

    private static byte[] Serialize(object obj) =>
        Encoding.UTF8.GetBytes(JsonSerializer.Serialize(obj));
}
