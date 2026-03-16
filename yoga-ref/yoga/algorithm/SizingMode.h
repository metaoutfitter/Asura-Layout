/*
 * Copyright (c) Meta Platforms, Inc. and affiliates.
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

#pragma once

#include <yoga/debug/AssertFatal.h>
#include <yoga/enums/MeasureMode.h>

namespace facebook::yoga {

enum class SizingMode {
  StretchFit,
  MaxContent,
  FitContent,
};

inline MeasureMode measureMode(SizingMode mode) {
  switch (mode) {
    case SizingMode::StretchFit:
      return MeasureMode::Exactly;
    case SizingMode::MaxContent:
      return MeasureMode::Undefined;
    case SizingMode::FitContent:
      return MeasureMode::AtMost;
    default:
      fatalWithMessage("Invalid SizingMode");
  }
}

inline SizingMode sizingMode(MeasureMode mode) {
  switch (mode) {
    case MeasureMode::Exactly:
      return SizingMode::StretchFit;
    case MeasureMode::Undefined:
      return SizingMode::MaxContent;
    case MeasureMode::AtMost:
      return SizingMode::FitContent;
    default:
      fatalWithMessage("Invalid MeasureMode");
  }
}

} // namespace facebook::yoga
