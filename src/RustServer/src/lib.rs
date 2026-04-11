use std::ffi::CString;
use std::os::raw::c_char;

// Removed ServerState entirely because C# manages its own view caching perfectly.
// We provide purely memory-safe stateless math computations.

/// Frees a string previously returned by `rustserver_diff_trees`.
///
/// # Safety
///
/// `s` must be a pointer returned by `rustserver_diff_trees`, or null.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rustserver_free_string(s: *mut c_char) {
    if s.is_null() {
        return;
    }
    unsafe {
        drop(CString::from_raw(s));
    }
}

/// Computes the JSON patch delta array statically.
/// If `out_len` > 0, the returned pointer is a valid UTF-8 CString you must free via `rustserver_free_string`.
///
/// # Safety
///
/// - `old_json_ptr` and `new_json_ptr` must point to valid UTF-8 byte buffers of at least
///   `old_json_len` and `new_json_len` bytes respectively, or be null.
/// - `out_len` must point to a valid `i32`, or be null.
/// - The caller must free the returned pointer via `rustserver_free_string`.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rustserver_diff_trees(
    old_json_ptr: *const u8,
    old_json_len: i32,
    new_json_ptr: *const u8,
    new_json_len: i32,
    out_len: *mut i32,
) -> *mut c_char {
    if old_json_ptr.is_null() || new_json_ptr.is_null() || old_json_len == 0 || new_json_len == 0 {
        if !out_len.is_null() {
            unsafe {
                *out_len = 0;
            }
        }
        return std::ptr::null_mut();
    }

    let old_bytes = unsafe { std::slice::from_raw_parts(old_json_ptr, old_json_len as usize) };
    let new_bytes = unsafe { std::slice::from_raw_parts(new_json_ptr, new_json_len as usize) };

    let old_tree: serde_json::Value = match serde_json::from_slice(old_bytes) {
        Ok(t) => t,
        Err(_) => {
            if !out_len.is_null() {
                unsafe {
                    *out_len = 0;
                }
            }
            return std::ptr::null_mut();
        }
    };

    let new_tree: serde_json::Value = match serde_json::from_slice(new_bytes) {
        Ok(t) => t,
        Err(_) => {
            if !out_len.is_null() {
                unsafe {
                    *out_len = 0;
                }
            }
            return std::ptr::null_mut();
        }
    };

    // Fast RFC6902 JSON Diff mathematically independent of state
    let patch = json_patch::diff(&old_tree, &new_tree);

    if patch.is_empty() {
        if !out_len.is_null() {
            unsafe {
                *out_len = 0;
            }
        }
        return std::ptr::null_mut();
    }

    if let Ok(patch_str) = serde_json::to_string(&patch) {
        if !out_len.is_null() {
            unsafe {
                *out_len = patch_str.len() as i32;
            }
        }
        if let Ok(c_str) = CString::new(patch_str) {
            return c_str.into_raw();
        }
        return std::ptr::null_mut();
    }

    if !out_len.is_null() {
        unsafe {
            *out_len = 0;
        }
    }
    std::ptr::null_mut()
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::ffi::CStr;

    /// Calls rustserver_diff_trees with two JSON strings, returns the patch as Option<String>.
    fn diff(old: &str, new: &str) -> Option<String> {
        let mut out_len: i32 = 0;
        let result = unsafe {
            rustserver_diff_trees(
                old.as_ptr() as *const u8,
                old.len() as i32,
                new.as_ptr() as *const u8,
                new.len() as i32,
                &mut out_len,
            )
        };
        if result.is_null() {
            None
        } else {
            let s = unsafe { CStr::from_ptr(result) }
                .to_string_lossy()
                .into_owned();
            unsafe { rustserver_free_string(result) };
            Some(s)
        }
    }

    #[test]
    fn test_null_old_pointer() {
        let new_json = b"{\"a\":1}";
        let mut out_len: i32 = -1;
        let result = unsafe {
            rustserver_diff_trees(
                std::ptr::null(),
                5,
                new_json.as_ptr(),
                new_json.len() as i32,
                &mut out_len,
            )
        };
        assert!(result.is_null());
        assert_eq!(out_len, 0);
    }

    #[test]
    fn test_null_new_pointer() {
        let old_json = b"{\"a\":1}";
        let mut out_len: i32 = -1;
        let result = unsafe {
            rustserver_diff_trees(
                old_json.as_ptr(),
                old_json.len() as i32,
                std::ptr::null(),
                5,
                &mut out_len,
            )
        };
        assert!(result.is_null());
        assert_eq!(out_len, 0);
    }

    #[test]
    fn test_zero_length_old() {
        let new_json = b"{\"a\":1}";
        let mut out_len: i32 = -1;
        let result = unsafe {
            rustserver_diff_trees(
                new_json.as_ptr(),
                0,
                new_json.as_ptr(),
                new_json.len() as i32,
                &mut out_len,
            )
        };
        assert!(result.is_null());
        assert_eq!(out_len, 0);
    }

    #[test]
    fn test_zero_length_new() {
        let old_json = b"{\"a\":1}";
        let mut out_len: i32 = -1;
        let result = unsafe {
            rustserver_diff_trees(
                old_json.as_ptr(),
                old_json.len() as i32,
                old_json.as_ptr(),
                0,
                &mut out_len,
            )
        };
        assert!(result.is_null());
        assert_eq!(out_len, 0);
    }

    #[test]
    fn test_invalid_json() {
        let invalid = b"not json at all";
        let valid = b"{\"a\":1}";
        let mut out_len: i32 = -1;
        let result = unsafe {
            rustserver_diff_trees(
                invalid.as_ptr(),
                invalid.len() as i32,
                valid.as_ptr(),
                valid.len() as i32,
                &mut out_len,
            )
        };
        assert!(result.is_null());
        assert_eq!(out_len, 0);
    }

    #[test]
    fn test_identical_json() {
        let result = diff(r#"{"a":1}"#, r#"{"a":1}"#);
        assert!(result.is_none());
    }

    #[test]
    fn test_simple_replace() {
        let result = diff(r#"{"a":1}"#, r#"{"a":2}"#).expect("expected a patch");
        assert!(result.contains("replace"));
        assert!(result.contains("/a"));
    }

    #[test]
    fn test_add_key() {
        let result = diff(r#"{"a":1}"#, r#"{"a":1,"b":2}"#).expect("expected a patch");
        assert!(result.contains("add"));
        assert!(result.contains("/b"));
    }

    #[test]
    fn test_remove_key() {
        let result = diff(r#"{"a":1,"b":2}"#, r#"{"a":1}"#).expect("expected a patch");
        assert!(result.contains("remove"));
        assert!(result.contains("/b"));
    }

    #[test]
    fn test_nested_object_diff() {
        let result = diff(r#"{"a":{"b":1}}"#, r#"{"a":{"b":2}}"#).expect("expected a patch");
        assert!(result.contains("replace"));
        assert!(result.contains("/a/b"));
    }

    #[test]
    fn test_array_diff() {
        let result = diff(r#"{"a":[1,2]}"#, r#"{"a":[1,3]}"#).expect("expected a patch");
        assert!(result.contains("/a/1"));
    }

    #[test]
    fn test_free_null_pointer() {
        // Should not crash
        unsafe { rustserver_free_string(std::ptr::null_mut()) };
    }
}
