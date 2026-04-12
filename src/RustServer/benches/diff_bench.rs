use criterion::{BenchmarkId, Criterion, black_box, criterion_group, criterion_main};
use serde_json::Value;
use std::ffi::CStr;
use std::os::raw::c_char;

// Import the FFI functions from the library crate
unsafe extern "C" {
    fn rustserver_diff_trees(
        old_json_ptr: *const u8,
        old_json_len: i32,
        new_json_ptr: *const u8,
        new_json_len: i32,
        out_len: *mut i32,
    ) -> *mut c_char;
    fn rustserver_apply_patch(
        json_ptr: *const u8,
        json_len: i32,
        patch_ptr: *const u8,
        patch_len: i32,
        out_len: *mut i32,
    ) -> *mut c_char;
    fn rustserver_free_string(s: *mut c_char);
}

fn generate_flat_object(count: usize, mutate_every: usize) -> (String, String) {
    let mut old = serde_json::Map::new();
    let mut new = serde_json::Map::new();
    for i in 0..count {
        let key = format!("field{i}");
        old.insert(key.clone(), Value::String(format!("value{i}")));
        if i % mutate_every == 0 {
            new.insert(key, Value::String(format!("changed{i}")));
        } else {
            new.insert(key, Value::String(format!("value{i}")));
        }
    }
    (
        serde_json::to_string(&Value::Object(old)).unwrap(),
        serde_json::to_string(&Value::Object(new)).unwrap(),
    )
}

fn generate_deep_nested(depth: usize, old_leaf: i64, new_leaf: i64) -> (String, String) {
    fn build(depth: usize, leaf_val: i64) -> Value {
        if depth == 0 {
            return serde_json::json!({"leaf": leaf_val});
        }
        serde_json::json!({
            format!("level{depth}"): build(depth - 1, leaf_val),
            format!("sibling{depth}"): format!("data{depth}")
        })
    }
    (
        serde_json::to_string(&build(depth, old_leaf)).unwrap(),
        serde_json::to_string(&build(depth, new_leaf)).unwrap(),
    )
}

fn generate_array_heavy(count: usize) -> (String, String) {
    let old_items: Vec<Value> = (0..count)
        .map(|i| serde_json::json!({"id": i, "name": format!("item{i}"), "value": i * 10}))
        .collect();
    let new_items: Vec<Value> = (0..count)
        .filter(|i| i % 15 != 0)
        .map(|i| {
            if i % 7 == 0 {
                serde_json::json!({"id": i, "name": format!("modified{i}"), "value": i * 10})
            } else {
                serde_json::json!({"id": i, "name": format!("item{i}"), "value": i * 10})
            }
        })
        .collect();
    (
        serde_json::to_string(&serde_json::json!({"items": old_items})).unwrap(),
        serde_json::to_string(&serde_json::json!({"items": new_items})).unwrap(),
    )
}

fn generate_very_large_state_tree() -> (String, String) {
    use serde_json::json;

    let mut old_departments = Vec::new();
    let mut new_departments = Vec::new();

    for d in 0..50 {
        let mut old_employees = Vec::new();
        let mut new_employees = Vec::new();

        for e in 0..20 {
            let should_mutate = e == d % 20;
            let id = d * 1000 + e;
            let salary = 75000 + ((d * 37 + e * 13) % 50000);

            let mut skills = Vec::new();
            for s in 0..22 {
                let skill_name = if should_mutate && s == 0 {
                    format!("updated_skill_{d}_{e}")
                } else {
                    format!("skill_{s}")
                };
                skills.push(json!({
                    "name": skill_name,
                    "level": (s * 3 + e) % 10 + 1,
                    "yearsExperience": (s * 7 + d) % 20 + 1
                }));
            }

            let name = if should_mutate {
                format!("Employee {e} (Promoted)")
            } else {
                format!("Employee {e}")
            };
            let email = if should_mutate {
                format!("emp{e}.new@dept{d}.example.com")
            } else {
                format!("emp{e}@dept{d}.example.com")
            };
            let last_review = if should_mutate {
                "2026-03-15"
            } else {
                "2025-12-01"
            };
            let perf_score = if should_mutate {
                3.0 + ((d * 17 + e * 23) % 200) as f64 / 100.0
            } else {
                ((d * 17 + e * 23) % 500) as f64 / 100.0
            };
            let emp_salary = if should_mutate { salary + 5000 } else { salary };

            let employee = json!({
                "id": id,
                "name": name,
                "email": email,
                "active": true,
                "salary": emp_salary,
                "profile": {
                    "address": {
                        "street": format!("{} Main St", 100 + e),
                        "city": format!("City_{d}"),
                        "state": "ST",
                        "zip": format!("{}", 10000 + d * 100 + e),
                        "country": "US"
                    },
                    "skills": skills,
                    "metadata": {
                        "hireDate": format!("20{:02}-{:02}-{:02}", 15 + (e % 10), (e % 12) + 1, (e % 28) + 1),
                        "lastReview": last_review,
                        "performanceScore": perf_score,
                        "notes": format!("Employee notes for emp {e} in department {d}. This contains detailed performance information and career progression data.")
                    }
                }
            });

            if should_mutate {
                // Old version without mutation
                let old_skills: Vec<Value> = (0..10)
                    .map(|s| {
                        json!({
                            "name": format!("skill_{s}"),
                            "level": (s * 3 + e) % 10 + 1,
                            "yearsExperience": (s * 7 + d) % 20 + 1
                        })
                    })
                    .collect();
                let old_emp = json!({
                    "id": id,
                    "name": format!("Employee {e}"),
                    "email": format!("emp{e}@dept{d}.example.com"),
                    "active": true,
                    "salary": salary,
                    "profile": {
                        "address": {
                            "street": format!("{} Main St", 100 + e),
                            "city": format!("City_{d}"),
                            "state": "ST",
                            "zip": format!("{}", 10000 + d * 100 + e),
                            "country": "US"
                        },
                        "skills": old_skills,
                        "metadata": {
                            "hireDate": format!("20{:02}-{:02}-{:02}", 15 + (e % 10), (e % 12) + 1, (e % 28) + 1),
                            "lastReview": "2025-12-01",
                            "performanceScore": ((d * 17 + e * 23) % 500) as f64 / 100.0,
                            "notes": format!("Employee notes for emp {e} in department {d}. This contains detailed performance information and career progression data.")
                        }
                    }
                });
                old_employees.push(old_emp);
            } else {
                old_employees.push(employee.clone());
            }
            new_employees.push(employee);
        }

        let dept_name_new = if d % 25 == 0 {
            format!("Department {d} (Restructured)")
        } else {
            format!("Department {d}")
        };
        let budget_new = if d % 25 == 0 {
            1500000 + d * 50000
        } else {
            1000000 + d * 50000
        };

        old_departments.push(json!({
            "id": d,
            "name": format!("Department {d}"),
            "budget": 1000000 + d * 50000,
            "location": format!("Building {}, Floor {}", d / 10 + 1, d % 10 + 1),
            "employees": old_employees
        }));
        new_departments.push(json!({
            "id": d,
            "name": dept_name_new,
            "budget": budget_new,
            "location": format!("Building {}, Floor {}", d / 10 + 1, d % 10 + 1),
            "employees": new_employees
        }));
    }

    let old_state = json!({
        "organization": {
            "name": "Acme Corp",
            "departments": old_departments,
            "totalEmployees": 1000,
            "fiscalYear": 2025
        },
        "metadata": {
            "version": 1,
            "generatedAt": "2025-06-01T00:00:00Z",
            "schema": "v2.1"
        }
    });

    let new_state = json!({
        "organization": {
            "name": "Acme Corp",
            "departments": new_departments,
            "totalEmployees": 1000,
            "fiscalYear": 2026
        },
        "metadata": {
            "version": 2,
            "generatedAt": "2026-01-15T00:00:00Z",
            "schema": "v2.1"
        }
    });

    (
        serde_json::to_string(&old_state).unwrap(),
        serde_json::to_string(&new_state).unwrap(),
    )
}

fn benchmark_cases() -> Vec<(&'static str, (String, String))> {
    vec![
        ("Small", generate_flat_object(10, 5)),
        ("Medium", generate_flat_object(100, 10)),
        ("Large", generate_flat_object(1000, 10)),
        ("DeepNested", generate_deep_nested(10, 1, 2)),
        ("ArrayHeavy", generate_array_heavy(150)),
        ("VeryLargeStateTree", generate_very_large_state_tree()),
    ]
}

fn bench_pure_rust_diff(c: &mut Criterion) {
    let mut group = c.benchmark_group("pure_rust_diff");

    let cases = benchmark_cases();

    for (name, (old_str, new_str)) in &cases {
        let old: Value = serde_json::from_str(old_str).unwrap();
        let new_val: Value = serde_json::from_str(new_str).unwrap();

        group.bench_with_input(BenchmarkId::new("json_patch_diff", name), name, |b, _| {
            b.iter(|| {
                let _patch = json_patch::diff(black_box(&old), black_box(&new_val));
            });
        });
    }

    group.finish();
}

fn bench_ffi_round_trip(c: &mut Criterion) {
    let mut group = c.benchmark_group("ffi_round_trip");

    let cases = benchmark_cases();

    for (name, (old_str, new_str)) in &cases {
        let old_bytes = old_str.as_bytes();
        let new_bytes = new_str.as_bytes();

        group.bench_with_input(
            BenchmarkId::new("rustserver_diff_trees", name),
            name,
            |b, _| {
                b.iter(|| {
                    let mut out_len: i32 = 0;
                    let result = unsafe {
                        rustserver_diff_trees(
                            black_box(old_bytes.as_ptr()),
                            old_bytes.len() as i32,
                            black_box(new_bytes.as_ptr()),
                            new_bytes.len() as i32,
                            &mut out_len,
                        )
                    };
                    if !result.is_null() {
                        let _s = unsafe { CStr::from_ptr(result) };
                        unsafe { rustserver_free_string(result) };
                    }
                });
            },
        );
    }

    group.finish();
}

fn bench_apply(c: &mut Criterion) {
    let mut group = c.benchmark_group("pure_rust_apply");

    let cases = benchmark_cases();

    for (name, (old_str, new_str)) in &cases {
        let old: Value = serde_json::from_str(old_str).unwrap();
        let new_val: Value = serde_json::from_str(new_str).unwrap();
        let patch_ops = json_patch::diff(&old, &new_val);

        group.bench_with_input(BenchmarkId::new("json_patch_apply", name), name, |b, _| {
            b.iter(|| {
                let mut doc = old.clone();
                json_patch::patch(&mut doc, &patch_ops).unwrap();
                black_box(&doc);
            });
        });
    }

    group.finish();
}

fn bench_ffi_apply(c: &mut Criterion) {
    let mut group = c.benchmark_group("ffi_apply");

    let cases: Vec<(&str, (String, String))> = vec![
        ("Small", generate_flat_object(10, 5)),
        ("Medium", generate_flat_object(100, 10)),
        ("Large", generate_flat_object(1000, 10)),
        ("DeepNested", generate_deep_nested(10, 1, 2)),
        ("ArrayHeavy", generate_array_heavy(150)),
        ("VeryLargeStateTree", generate_very_large_state_tree()),
    ];

    for (name, (old_str, new_str)) in &cases {
        let old: Value = serde_json::from_str(old_str).unwrap();
        let new_val: Value = serde_json::from_str(new_str).unwrap();
        let patch_ops = json_patch::diff(&old, &new_val);
        let patch_json = serde_json::to_string(&patch_ops).unwrap();
        let doc_bytes = old_str.as_bytes();
        let patch_bytes = patch_json.as_bytes();

        group.bench_with_input(
            BenchmarkId::new("rustserver_apply_patch", name),
            name,
            |b, _| {
                b.iter(|| {
                    let mut out_len: i32 = 0;
                    let result = unsafe {
                        rustserver_apply_patch(
                            black_box(doc_bytes.as_ptr()),
                            doc_bytes.len() as i32,
                            black_box(patch_bytes.as_ptr()),
                            patch_bytes.len() as i32,
                            &mut out_len,
                        )
                    };
                    if !result.is_null() {
                        let _s = unsafe { CStr::from_ptr(result) };
                        unsafe { rustserver_free_string(result) };
                    }
                });
            },
        );
    }

    group.finish();
}

criterion_group!(
    benches,
    bench_pure_rust_diff,
    bench_ffi_round_trip,
    bench_apply,
    bench_ffi_apply
);
criterion_main!(benches);
