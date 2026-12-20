# Platform adapters

The Android adapter uses Google Play Games 2.3.0. It copies native results before releasing buffers and reports the vendor result without retaining native memory.

The iOS adapter uses the system GameKit framework. It checks authorization before loading friends, preserves native callbacks for the duration of each request, and reports the original platform outcome.
