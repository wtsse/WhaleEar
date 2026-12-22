plugins {
    id("com.android.application")
}

android {
    namespace = "com.whaleear.app"
    compileSdk = 35

    defaultConfig {
        applicationId = "com.whaleear.app"
        minSdk = 26
        targetSdk = 35
        versionCode = 1
        versionName = "1.0"
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    signingConfigs {
        // 自用：用本机 debug 证书签 release，装得上就行
        create("self") {
            storeFile = file(System.getProperty("user.home") + "/.android/debug.keystore")
            storePassword = "android"
            keyAlias = "androiddebugkey"
            keyPassword = "android"
        }
    }

    buildTypes {
        release {
            isMinifyEnabled = false
            signingConfig = signingConfigs.getByName("self")
        }
    }
}
