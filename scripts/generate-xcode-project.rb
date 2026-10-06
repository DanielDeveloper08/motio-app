#!/usr/bin/env ruby
require 'xcodeproj'
require 'fileutils'

root = File.expand_path('../ios', __dir__)
path = File.join(root, 'Motio.xcodeproj')
project = Xcodeproj::Project.new(path)
project.root_object.attributes['LastUpgradeCheck'] = '2630'
project.root_object.development_region = 'es'
app = project.new_target(:application, 'Motio', :ios, '26.0')
unit = project.new_target(:unit_test_bundle, 'MotioTests', :ios, '26.0')
ui = project.new_target(:ui_test_bundle, 'MotioUITests', :ios, '26.0')
unit.add_dependency(app)
ui.add_dependency(app)

%w[Motio MotioTests MotioUITests].zip([app, unit, ui]).each do |folder, target|
  group = project.main_group.new_group(folder, folder)
  Dir.glob(File.join(root, folder, '**', '*.swift')).sort.each do |source|
    target.source_build_phase.add_file_reference(group.new_file(source.delete_prefix(File.join(root, folder) + '/')))
  end
  target.build_configurations.each do |config|
    settings = config.build_settings
    settings['SWIFT_VERSION'] = '6.0'
    settings['SWIFT_STRICT_CONCURRENCY'] = 'complete'
    settings['IPHONEOS_DEPLOYMENT_TARGET'] = '26.0'
    settings['TARGETED_DEVICE_FAMILY'] = '1'
    settings['CODE_SIGN_STYLE'] = 'Automatic'
    settings['PRODUCT_BUNDLE_IDENTIFIER'] = "com.ozera.#{folder.downcase}"
    settings['GENERATE_INFOPLIST_FILE'] = 'YES'
    settings['SWIFT_EMIT_LOC_STRINGS'] = 'YES'
    settings['MARKETING_VERSION'] = '0.1.0'
    settings['CURRENT_PROJECT_VERSION'] = '1'
    settings['SWIFT_ACTIVE_COMPILATION_CONDITIONS'] = 'DEBUG' if config.name == 'Debug'
  end
end

resources = project.main_group.find_subpath('Motio', false)
app.resources_build_phase.add_file_reference(resources.new_file('Resources/Assets.xcassets'))
config_group = project.main_group.new_group('Config', 'Config')
app.build_configurations.each do |config|
  config.base_configuration_reference = config_group.new_file("#{config.name}.xcconfig")
  config.build_settings['INFOPLIST_FILE'] = "Config/Info.#{config.name}.plist"
  config.build_settings['INFOPLIST_KEY_CFBundleDisplayName'] = 'Motio'
  config.build_settings['INFOPLIST_KEY_UILaunchScreen_Generation'] = 'YES'
  config.build_settings['INFOPLIST_KEY_UIApplicationSceneManifest_Generation'] = 'YES'
  config.build_settings['INFOPLIST_KEY_UISupportedInterfaceOrientations'] = 'UIInterfaceOrientationPortrait'
  config.build_settings['ASSETCATALOG_COMPILER_APPICON_NAME'] = 'AppIcon'
  config.build_settings['ENABLE_PREVIEWS'] = 'YES'
end
unit.build_configurations.each do |config|
  config.build_settings['TEST_HOST'] = '$(BUILT_PRODUCTS_DIR)/Motio.app/$(BUNDLE_EXECUTABLE_FOLDER_PATH)/Motio'
  config.build_settings['BUNDLE_LOADER'] = '$(TEST_HOST)'
end
ui.build_configurations.each do |config|
  config.build_settings['TEST_TARGET_NAME'] = 'Motio'
end
project.save
scheme = Xcodeproj::XCScheme.new
scheme.add_build_target(app)
scheme.add_test_target(unit)
scheme.add_test_target(ui)
scheme.set_launch_target(app)
scheme.save_as(path, 'Motio', true)
puts path
