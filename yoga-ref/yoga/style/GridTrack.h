/*
 * Copyright (c) Meta Platforms, Inc. and affiliates.
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

#pragma once

#include <yoga/style/StyleSizeLength.h>
#include <vector>

namespace facebook::yoga {

struct GridTrackSize {
  StyleSizeLength minSizingFunction;
  StyleSizeLength maxSizingFunction;

  float baseSize = 0.0f;
  float growthLimit = 0.0f;
  bool infinitelyGrowable = false;

  constexpr static GridTrackSize auto_() {
    return GridTrackSize{
        .minSizingFunction = StyleSizeLength::ofAuto(),
        .maxSizingFunction = StyleSizeLength::ofAuto()};
  }

  constexpr static GridTrackSize length(float points) {
    auto len = StyleSizeLength::points(points);
    return GridTrackSize{.minSizingFunction = len, .maxSizingFunction = len};
  }

  constexpr static GridTrackSize fr(float fraction) {
    return GridTrackSize{
        .minSizingFunction = StyleSizeLength::ofAuto(),
        .maxSizingFunction = StyleSizeLength::stretch(fraction)};
  }

  constexpr static GridTrackSize percent(float percentage) {
    return GridTrackSize{
        .minSizingFunction = StyleSizeLength::percent(percentage),
        .maxSizingFunction = StyleSizeLength::percent(percentage)};
  }

  constexpr static GridTrackSize minmax(
      StyleSizeLength min,
      StyleSizeLength max) {
    return GridTrackSize{.minSizingFunction = min, .maxSizingFunction = max};
  }

  bool operator==(const GridTrackSize& other) const = default;
};

using GridTrackList = std::vector<GridTrackSize>;

} // namespace facebook::yoga
