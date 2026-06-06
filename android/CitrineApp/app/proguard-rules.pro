# Add project specific ProGuard rules here.
# Keep all classes in the app package
-keep class com.citrine.enterprise.** { *; }

# Keep location services
-keep class com.google.android.gms.location.** { *; }

# Keep Material components
-keep class com.google.android.material.** { *; }
