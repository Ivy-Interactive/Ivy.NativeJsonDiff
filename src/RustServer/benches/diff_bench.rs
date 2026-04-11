use criterion::{BenchmarkId, Criterion, black_box, criterion_group, criterion_main};
use serde_json::Value;
use std::ffi::CStr;
use std::os::raw::c_char;

// Import the FFI functions from the library crate
extern "C" {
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

fn bench_pure_rust_diff(c: &mut Criterion) {
    let mut group = c.benchmark_group("pure_rust_diff");

    let cases: Vec<(&str, (String, String))> = vec![
        ("Small", generate_flat_object(10, 5)),
        ("Medium", generate_flat_object(100, 10)),
        ("Large", generate_flat_object(1000, 10)),
        ("DeepNested", generate_deep_nested(10, 1, 2)),
        ("ArrayHeavy", generate_array_heavy(150)),
    ];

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

    let cases: Vec<(&str, (String, String))> = vec![
        ("Small", generate_flat_object(10, 5)),
        ("Medium", generate_flat_object(100, 10)),
        ("Large", generate_flat_object(1000, 10)),
        ("DeepNested", generate_deep_nested(10, 1, 2)),
        ("ArrayHeavy", generate_array_heavy(150)),
    ];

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

    let cases: Vec<(&str, (String, String))> = vec![
        ("Small", generate_flat_object(10, 5)),
        ("Medium", generate_flat_object(100, 10)),
        ("Large", generate_flat_object(1000, 10)),
        ("DeepNested", generate_deep_nested(10, 1, 2)),
        ("ArrayHeavy", generate_array_heavy(150)),
    ];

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
